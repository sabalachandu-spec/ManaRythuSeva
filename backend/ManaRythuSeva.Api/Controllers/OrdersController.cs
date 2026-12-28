using System.Security.Claims;
using ManaRythuSeva.Api.Data;
using ManaRythuSeva.Api.DTOs;
using ManaRythuSeva.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ManaRythuSeva.Api.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize]
public sealed class OrdersController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PurchaseOrderResponse>>> GetMine(
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        IQueryable<PurchaseOrder> query;
        if (User.IsInRole(AppRoles.Buyer))
        {
            var buyerId = await dbContext.BuyerProfiles.Where(item => item.UserId == userId)
                .Select(item => (Guid?)item.Id).SingleOrDefaultAsync(cancellationToken);
            if (buyerId is null)
            {
                return NotFound();
            }

            query = dbContext.PurchaseOrders.AsNoTracking().Where(item => item.BuyerId == buyerId);
        }
        else if (User.IsInRole(AppRoles.Farmer))
        {
            var farmerId = await dbContext.FarmerProfiles.Where(item => item.UserId == userId)
                .Select(item => (Guid?)item.Id).SingleOrDefaultAsync(cancellationToken);
            if (farmerId is null)
            {
                return NotFound();
            }

            query = dbContext.PurchaseOrders.AsNoTracking().Where(item => item.FarmerId == farmerId);
        }
        else if (User.IsInRole(AppRoles.Admin))
        {
            query = dbContext.PurchaseOrders.AsNoTracking();
        }
        else
        {
            return Forbid();
        }

        var orders = await query.OrderByDescending(item => item.CreatedAt).ToListAsync(cancellationToken);
        return Ok(await ToResponsesAsync(orders, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PurchaseOrderResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var order = await dbContext.PurchaseOrders.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }

        if (!await CanViewAsync(order, cancellationToken))
        {
            return NotFound();
        }

        return Ok((await ToResponsesAsync([order], cancellationToken))[0]);
    }

    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<PurchaseOrderResponse>> UpdateStatus(
        Guid id,
        UpdateOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.PurchaseOrders.SingleOrDefaultAsync(
            item => item.Id == id, cancellationToken);
        if (order is null)
        {
            return NotFound();
        }
        if (!await CanViewAsync(order, cancellationToken))
        {
            return NotFound();
        }

        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isFarmer = User.IsInRole(AppRoles.Farmer);
        var isBuyer = User.IsInRole(AppRoles.Buyer);
        if (isBuyer && !isAdmin)
        {
            if (request.Status != "cancelled" || order.Status != "pending")
            {
                return Forbid();
            }
        }
        else if (!isAdmin && !isFarmer)
        {
            return Forbid();
        }

        var allowed = isAdmin || (order.Status, request.Status) switch
        {
            ("pending", "confirmed") => true,
            ("pending", "cancelled") => true,
            ("confirmed", "in_transit") => true,
            ("confirmed", "cancelled") => true,
            ("in_transit", "delivered") => true,
            _ => false
        };
        if (!allowed)
        {
            return Conflict(new ProblemDetails { Title = "This order status transition is not allowed." });
        }

        if (request.Status == "cancelled")
        {
            if (order.Status is not ("pending" or "confirmed"))
            {
                return Conflict(new ProblemDetails { Title = "Only pending or confirmed orders can be cancelled." });
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var items = await dbContext.OrderItems
                .Where(item => item.PurchaseOrderId == order.Id)
                .ToListAsync(cancellationToken);
            foreach (var item in items)
            {
                var listing = await dbContext.ProductListings.SingleOrDefaultAsync(
                    listing => listing.Id == item.ListingId, cancellationToken);
                if (listing is null)
                {
                    continue;
                }

                listing.Quantity += item.Quantity;
                if (listing.Status == "sold")
                {
                    listing.Status = "active";
                }
                listing.UpdatedAt = DateTimeOffset.UtcNow;
            }

            order.Status = request.Status;
            order.UpdatedAt = DateTimeOffset.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok((await ToResponsesAsync([order], cancellationToken))[0]);
        }

        order.Status = request.Status;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok((await ToResponsesAsync([order], cancellationToken))[0]);
    }

    private async Task<bool> CanViewAsync(PurchaseOrder order, CancellationToken cancellationToken)
    {
        if (User.IsInRole(AppRoles.Admin))
        {
            return true;
        }
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return false;
        }

        if (User.IsInRole(AppRoles.Buyer))
        {
            return await dbContext.BuyerProfiles.AnyAsync(
                item => item.Id == order.BuyerId && item.UserId == userId, cancellationToken);
        }
        if (User.IsInRole(AppRoles.Farmer))
        {
            return await dbContext.FarmerProfiles.AnyAsync(
                item => item.Id == order.FarmerId && item.UserId == userId, cancellationToken);
        }

        return false;
    }

    private async Task<IReadOnlyList<PurchaseOrderResponse>> ToResponsesAsync(
        IReadOnlyCollection<PurchaseOrder> orders,
        CancellationToken cancellationToken)
    {
        if (orders.Count == 0)
        {
            return [];
        }

        var orderIds = orders.Select(item => item.Id).ToArray();
        var items = await dbContext.OrderItems.AsNoTracking()
            .Where(item => orderIds.Contains(item.PurchaseOrderId))
            .OrderBy(item => item.CreatedAt)
            .ToListAsync(cancellationToken);
        return orders.Select(order => new PurchaseOrderResponse(
            order.Id, order.OrderNumber, order.BuyerId, order.FarmerId, order.Status, order.Subtotal,
            order.DeliveryAddress, order.DeliveryDate, order.Notes, order.CreatedAt,
            items.Where(item => item.PurchaseOrderId == order.Id)
                .Select(item => new OrderItemResponse(
                    item.Id, item.ListingId, item.CommodityId, item.Quantity,
                    item.Unit, item.UnitPrice, item.LineTotal))
                .ToArray())).ToArray();
    }
}
