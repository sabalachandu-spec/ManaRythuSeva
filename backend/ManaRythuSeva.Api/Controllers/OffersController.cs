using System.Data;
using System.Security.Claims;
using ManaRythuSeva.Api.Data;
using ManaRythuSeva.Api.DTOs;
using ManaRythuSeva.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ManaRythuSeva.Api.Controllers;

[ApiController]
[Route("api/offers")]
[Authorize]
public sealed class OffersController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BuyerOfferResponse>>> GetMine(
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        IQueryable<BuyerOffer> query;
        if (User.IsInRole(AppRoles.Buyer))
        {
            var buyerId = await dbContext.BuyerProfiles.Where(item => item.UserId == userId)
                .Select(item => (Guid?)item.Id).SingleOrDefaultAsync(cancellationToken);
            if (buyerId is null)
            {
                return NotFound();
            }

            query = dbContext.BuyerOffers.AsNoTracking().Where(item => item.BuyerId == buyerId);
        }
        else if (User.IsInRole(AppRoles.Farmer))
        {
            var farmerId = await dbContext.FarmerProfiles.Where(item => item.UserId == userId)
                .Select(item => (Guid?)item.Id).SingleOrDefaultAsync(cancellationToken);
            if (farmerId is null)
            {
                return NotFound();
            }

            query = dbContext.BuyerOffers.AsNoTracking()
                .Where(item => dbContext.ProductListings.Any(listing =>
                    listing.Id == item.ListingId && listing.FarmerId == farmerId));
        }
        else if (User.IsInRole(AppRoles.Admin))
        {
            query = dbContext.BuyerOffers.AsNoTracking();
        }
        else
        {
            return Forbid();
        }

        var offers = await query
            .Join(dbContext.ProductListings.AsNoTracking(), offer => offer.ListingId, listing => listing.Id,
                (offer, listing) => new { offer, listing.Title })
            .OrderByDescending(item => item.offer.CreatedAt)
            .Select(item => new BuyerOfferResponse(
                item.offer.Id, item.offer.BuyerId, item.offer.ListingId, item.Title,
                item.offer.OfferedQuantity, item.offer.OfferedPricePerUnit, item.offer.Message,
                item.offer.Status, item.offer.ExpiresAt, item.offer.CreatedAt))
            .ToListAsync(cancellationToken);
        return Ok(offers);
    }

    [HttpPost("{listingId:guid}")]
    [Authorize(Roles = AppRoles.Buyer)]
    public async Task<ActionResult<BuyerOfferResponse>> Create(
        Guid listingId,
        CreateOfferRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        var buyerId = await dbContext.BuyerProfiles.Where(item => item.UserId == userId)
            .Select(item => (Guid?)item.Id).SingleOrDefaultAsync(cancellationToken);
        if (buyerId is null)
        {
            return NotFound();
        }

        var listing = await dbContext.ProductListings.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == listingId && item.Status == "active", cancellationToken);
        if (listing is null)
        {
            return NotFound();
        }
        if (request.OfferedQuantity > listing.Quantity)
        {
            return BadRequest(new ProblemDetails { Title = "Offer quantity exceeds available listing quantity." });
        }
        if (request.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            return BadRequest(new ProblemDetails { Title = "Offer expiry must be in the future." });
        }

        var offer = new BuyerOffer
        {
            BuyerId = buyerId.Value,
            ListingId = listingId,
            OfferedQuantity = request.OfferedQuantity,
            OfferedPricePerUnit = request.OfferedPricePerUnit,
            Message = request.Message?.Trim(),
            ExpiresAt = request.ExpiresAt
        };
        dbContext.BuyerOffers.Add(offer);
        await dbContext.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetMine), new { id = offer.Id },
            new BuyerOfferResponse(
                offer.Id, offer.BuyerId, offer.ListingId, listing.Title, offer.OfferedQuantity,
                offer.OfferedPricePerUnit, offer.Message, offer.Status, offer.ExpiresAt, offer.CreatedAt));
    }

    [HttpPut("{id:guid}/decision")]
    [Authorize(Roles = AppRoles.Farmer + "," + AppRoles.Admin)]
    public async Task<ActionResult<BuyerOfferResponse>> Decide(
        Guid id,
        OfferDecisionRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var offer = await dbContext.BuyerOffers.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (offer is null)
        {
            return NotFound();
        }
        if (offer.Status != "pending")
        {
            return Conflict(new ProblemDetails { Title = "Only pending offers can be decided." });
        }
        if (offer.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            offer.Status = "expired";
            offer.UpdatedAt = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Conflict(new ProblemDetails { Title = "This offer has expired." });
        }

        var listing = await dbContext.ProductListings.SingleOrDefaultAsync(
            item => item.Id == offer.ListingId, cancellationToken);
        if (listing is null)
        {
            return NotFound();
        }
        if (!User.IsInRole(AppRoles.Admin))
        {
            var isOwner = await dbContext.FarmerProfiles.AnyAsync(
                item => item.Id == listing.FarmerId && item.UserId == userId, cancellationToken);
            if (!isOwner)
            {
                return Forbid();
            }
        }

        if (request.Status == "accepted")
        {
            if (listing.Status != "active" || offer.OfferedQuantity > listing.Quantity)
            {
                return Conflict(new ProblemDetails { Title = "The listing no longer has enough available quantity." });
            }

            var buyer = await dbContext.BuyerProfiles.FindAsync([offer.BuyerId], cancellationToken);
            if (buyer is null)
            {
                return Conflict(new ProblemDetails { Title = "The buyer profile for this offer no longer exists." });
            }

            offer.Status = "accepted";
            offer.UpdatedAt = DateTimeOffset.UtcNow;
            var lineTotal = decimal.Round(
                offer.OfferedQuantity * offer.OfferedPricePerUnit, 2, MidpointRounding.AwayFromZero);
            var order = new PurchaseOrder
            {
                Id = Guid.NewGuid(),
                BuyerId = offer.BuyerId,
                FarmerId = listing.FarmerId,
                AcceptedOfferId = offer.Id,
                OrderNumber = $"MRS-{Guid.NewGuid():N}".ToUpperInvariant(),
                Subtotal = lineTotal,
                DeliveryAddress = buyer.Address
            };
            dbContext.PurchaseOrders.Add(order);
            dbContext.OrderItems.Add(new OrderItem
            {
                PurchaseOrderId = order.Id,
                ListingId = listing.Id,
                CommodityId = listing.CommodityId,
                Quantity = offer.OfferedQuantity,
                Unit = listing.Unit,
                UnitPrice = offer.OfferedPricePerUnit,
                LineTotal = lineTotal
            });

            listing.Quantity -= offer.OfferedQuantity;
            if (listing.Quantity == 0)
            {
                listing.Status = "sold";
            }
            listing.UpdatedAt = DateTimeOffset.UtcNow;
        }
        else
        {
            offer.Status = "rejected";
            offer.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new BuyerOfferResponse(
            offer.Id, offer.BuyerId, offer.ListingId, listing.Title, offer.OfferedQuantity,
            offer.OfferedPricePerUnit, offer.Message, offer.Status, offer.ExpiresAt, offer.CreatedAt));
    }
}
