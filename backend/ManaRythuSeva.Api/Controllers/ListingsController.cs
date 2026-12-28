using System.Security.Claims;
using ManaRythuSeva.Api.Data;
using ManaRythuSeva.Api.DTOs;
using ManaRythuSeva.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ManaRythuSeva.Api.Controllers;

[ApiController]
[Route("api/listings")]
public sealed class ListingsController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<ProductListingResponse>>> GetAll(
        [FromQuery] Guid? commodityId,
        CancellationToken cancellationToken)
    {
        var query = dbContext.ProductListings.AsNoTracking()
            .Where(item => item.Status == "active");
        if (commodityId.HasValue)
        {
            query = query.Where(item => item.CommodityId == commodityId.Value);
        }

        var listings = await query.OrderByDescending(item => item.CreatedAt).ToListAsync(cancellationToken);
        return Ok(await ToResponsesAsync(listings, cancellationToken));
    }

    [HttpGet("mine")]
    [Authorize(Roles = AppRoles.Farmer)]
    public async Task<ActionResult<IReadOnlyList<ProductListingResponse>>> GetMine(
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        var farmerId = await dbContext.FarmerProfiles
            .Where(profile => profile.UserId == userId)
            .Select(profile => (Guid?)profile.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (farmerId is null)
        {
            return NotFound();
        }

        var listings = await dbContext.ProductListings.AsNoTracking()
            .Where(listing => listing.FarmerId == farmerId)
            .OrderByDescending(listing => listing.CreatedAt)
            .ToListAsync(cancellationToken);
        return Ok(await ToResponsesAsync(listings, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ProductListingResponse>> Get(
        Guid id,
        CancellationToken cancellationToken)
    {
        var listing = await dbContext.ProductListings.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (listing is null)
        {
            return NotFound();
        }

        if (listing.Status != "active" && !await CanManageAsync(listing.FarmerId, cancellationToken))
        {
            return NotFound();
        }

        var responses = await ToResponsesAsync([listing], cancellationToken);
        return Ok(responses[0]);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Farmer + "," + AppRoles.Admin)]
    public async Task<ActionResult<ProductListingResponse>> Create(
        ProductListingRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        var farmer = await dbContext.FarmerProfiles.SingleOrDefaultAsync(
            item => item.UserId == userId, cancellationToken);
        if (farmer is null)
        {
            return Forbid();
        }

        if (!await dbContext.Commodities.AnyAsync(
                item => item.Id == request.CommodityId && item.IsActive, cancellationToken))
        {
            return BadRequest(new ProblemDetails { Title = "Commodity is unavailable." });
        }

        var listing = new ProductListing
        {
            Id = Guid.NewGuid(),
            FarmerId = farmer.Id,
            CommodityId = request.CommodityId,
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Quantity = request.Quantity,
            Unit = request.Unit.Trim(),
            PricePerUnit = request.PricePerUnit,
            AvailableFrom = request.AvailableFrom,
            AvailableUntil = request.AvailableUntil,
            Status = request.Status
        };
        dbContext.ProductListings.Add(listing);
        AddImages(listing.Id, request.Images);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = (await ToResponsesAsync([listing], cancellationToken))[0];
        return CreatedAtAction(nameof(Get), new { id = listing.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.Farmer + "," + AppRoles.Admin)]
    public async Task<ActionResult<ProductListingResponse>> Update(
        Guid id,
        ProductListingRequest request,
        CancellationToken cancellationToken)
    {
        var listing = await dbContext.ProductListings.SingleOrDefaultAsync(
            item => item.Id == id, cancellationToken);
        if (listing is null)
        {
            return NotFound();
        }
        if (!await CanManageAsync(listing.FarmerId, cancellationToken))
        {
            return Forbid();
        }
        if (!await dbContext.Commodities.AnyAsync(
                item => item.Id == request.CommodityId && item.IsActive, cancellationToken))
        {
            return BadRequest(new ProblemDetails { Title = "Commodity is unavailable." });
        }

        listing.CommodityId = request.CommodityId;
        listing.Title = request.Title.Trim();
        listing.Description = request.Description?.Trim();
        listing.Quantity = request.Quantity;
        listing.Unit = request.Unit.Trim();
        listing.PricePerUnit = request.PricePerUnit;
        listing.AvailableFrom = request.AvailableFrom;
        listing.AvailableUntil = request.AvailableUntil;
        listing.Status = request.Status;
        listing.UpdatedAt = DateTimeOffset.UtcNow;
        var images = await dbContext.ListingImages
            .Where(item => item.ListingId == id)
            .ToListAsync(cancellationToken);
        dbContext.ListingImages.RemoveRange(images);
        AddImages(id, request.Images);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = (await ToResponsesAsync([listing], cancellationToken))[0];
        return Ok(response);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.Farmer + "," + AppRoles.Admin)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var listing = await dbContext.ProductListings.SingleOrDefaultAsync(
            item => item.Id == id, cancellationToken);
        if (listing is null)
        {
            return NotFound();
        }
        if (!await CanManageAsync(listing.FarmerId, cancellationToken))
        {
            return Forbid();
        }

        dbContext.ProductListings.Remove(listing);
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<bool> CanManageAsync(Guid farmerId, CancellationToken cancellationToken)
    {
        if (User.IsInRole(AppRoles.Admin))
        {
            return true;
        }

        return Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) &&
            await dbContext.FarmerProfiles.AnyAsync(
                profile => profile.Id == farmerId && profile.UserId == userId, cancellationToken);
    }

    private void AddImages(Guid listingId, IEnumerable<ListingImageRequest> images)
    {
        dbContext.ListingImages.AddRange(images.Select(image => new ListingImage
        {
            ListingId = listingId,
            ImageUrl = image.ImageUrl,
            AltText = image.AltText?.Trim(),
            DisplayOrder = image.DisplayOrder,
            IsPrimary = image.IsPrimary
        }));
    }

    private async Task<IReadOnlyList<ProductListingResponse>> ToResponsesAsync(
        IReadOnlyCollection<ProductListing> listings,
        CancellationToken cancellationToken)
    {
        if (listings.Count == 0)
        {
            return [];
        }

        var listingIds = listings.Select(item => item.Id).ToArray();
        var commodityIds = listings.Select(item => item.CommodityId).Distinct().ToArray();
        var commodities = await dbContext.Commodities.AsNoTracking()
            .Where(item => commodityIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var images = await dbContext.ListingImages.AsNoTracking()
            .Where(item => listingIds.Contains(item.ListingId))
            .OrderBy(item => item.DisplayOrder)
            .ToListAsync(cancellationToken);

        return listings.Select(item => new ProductListingResponse(
            item.Id, item.FarmerId, item.CommodityId, commodities[item.CommodityId].Name,
            item.Title, item.Description, item.Quantity, item.Unit, item.PricePerUnit,
            item.AvailableFrom, item.AvailableUntil, item.Status,
            images.Where(image => image.ListingId == item.Id)
                .Select(image => new ListingImageResponse(
                    image.Id, image.ImageUrl, image.AltText, image.DisplayOrder, image.IsPrimary))
                .ToArray())).ToArray();
    }
}
