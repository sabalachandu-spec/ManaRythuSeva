using System.Security.Claims;
using ManaRythuSeva.Api.Data;
using ManaRythuSeva.Api.DTOs;
using ManaRythuSeva.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ManaRythuSeva.Api.Controllers;

[ApiController]
[Route("api/farmers")]
[Authorize]
public sealed class FarmersController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("{userId:guid}")]
    public async Task<ActionResult<FarmerProfileResponse>> Get(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var profile = await dbContext.FarmerProfiles.AsNoTracking()
            .Where(item => item.UserId == userId)
            .Join(dbContext.AppUsers.AsNoTracking(), item => item.UserId, user => user.Id,
                (item, user) => new FarmerProfileResponse(
                    item.Id, item.UserId, user.FullName, user.Phone, item.FarmName,
                    item.Address, item.City, item.State, item.PostalCode, item.FarmSizeAcres))
            .SingleOrDefaultAsync(cancellationToken);
        if (profile is null)
        {
            return NotFound();
        }

        if (!IsOwnerOrAdmin(userId))
        {
            return Forbid();
        }

        return Ok(profile);
    }

    [HttpPut("me")]
    [Authorize(Roles = AppRoles.Farmer + "," + AppRoles.Admin)]
    public async Task<ActionResult<FarmerProfileResponse>> Update(
        UpdateFarmerProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized();
        }

        var profile = await dbContext.FarmerProfiles.SingleOrDefaultAsync(
            item => item.UserId == userId, cancellationToken);
        var user = await dbContext.AppUsers.FindAsync([userId], cancellationToken);
        if (profile is null || user is null)
        {
            return NotFound();
        }

        profile.FarmName = request.FarmName?.Trim();
        profile.Address = request.Address?.Trim();
        profile.City = request.City?.Trim();
        profile.State = request.State?.Trim();
        profile.PostalCode = request.PostalCode?.Trim();
        profile.FarmSizeAcres = request.FarmSizeAcres;
        profile.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new FarmerProfileResponse(
            profile.Id, profile.UserId, user.FullName, user.Phone, profile.FarmName,
            profile.Address, profile.City, profile.State, profile.PostalCode, profile.FarmSizeAcres));
    }

    private bool IsOwnerOrAdmin(Guid userId) =>
        User.IsInRole(AppRoles.Admin) ||
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserId) &&
        currentUserId == userId;
}
