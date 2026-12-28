using System.Security.Claims;
using ManaRythuSeva.Api.Data;
using ManaRythuSeva.Api.DTOs;
using ManaRythuSeva.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ManaRythuSeva.Api.Controllers;

[ApiController]
[Route("api/buyers")]
[Authorize]
public sealed class BuyersController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("{userId:guid}")]
    public async Task<ActionResult<BuyerProfileResponse>> Get(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var profile = await dbContext.BuyerProfiles.AsNoTracking()
            .Where(item => item.UserId == userId)
            .Join(dbContext.AppUsers.AsNoTracking(), item => item.UserId, user => user.Id,
                (item, user) => new BuyerProfileResponse(
                    item.Id, item.UserId, user.FullName, user.Phone, item.OrganizationName,
                    item.Address, item.City, item.State, item.PostalCode, item.TaxNumber))
            .SingleOrDefaultAsync(cancellationToken);
        if (profile is null)
        {
            return NotFound();
        }

        if (!User.IsInRole(AppRoles.Admin) &&
            (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserId) ||
             currentUserId != userId))
        {
            return Forbid();
        }

        return Ok(profile);
    }

    [HttpPut("me")]
    [Authorize(Roles = AppRoles.Buyer + "," + AppRoles.Admin)]
    public async Task<ActionResult<BuyerProfileResponse>> Update(
        UpdateBuyerProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        var profile = await dbContext.BuyerProfiles.SingleOrDefaultAsync(
            item => item.UserId == userId, cancellationToken);
        var user = await dbContext.AppUsers.FindAsync([userId], cancellationToken);
        if (profile is null || user is null)
        {
            return NotFound();
        }

        profile.OrganizationName = request.OrganizationName?.Trim();
        profile.Address = request.Address?.Trim();
        profile.City = request.City?.Trim();
        profile.State = request.State?.Trim();
        profile.PostalCode = request.PostalCode?.Trim();
        profile.TaxNumber = request.TaxNumber?.Trim();
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new BuyerProfileResponse(
            profile.Id, profile.UserId, user.FullName, user.Phone, profile.OrganizationName,
            profile.Address, profile.City, profile.State, profile.PostalCode, profile.TaxNumber));
    }
}
