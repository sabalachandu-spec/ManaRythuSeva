using ManaRythuSeva.Api.Data;
using ManaRythuSeva.Api.DTOs;
using ManaRythuSeva.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ManaRythuSeva.Api.Controllers;

[ApiController]
[Route("api/commodities")]
public sealed class CommoditiesController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<CommodityResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var commodities = await dbContext.Commodities.AsNoTracking()
            .Where(item => item.IsActive)
            .OrderBy(item => item.Name)
            .Select(item => new CommodityResponse(
                item.Id, item.Name, item.Category, item.DefaultUnit, item.Description, item.IsActive))
            .ToListAsync(cancellationToken);
        return Ok(commodities);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<CommodityResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var commodity = await dbContext.Commodities.AsNoTracking()
            .Where(item => item.Id == id && item.IsActive)
            .Select(item => new CommodityResponse(
                item.Id, item.Name, item.Category, item.DefaultUnit, item.Description, item.IsActive))
            .SingleOrDefaultAsync(cancellationToken);
        return commodity is null ? NotFound() : Ok(commodity);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<CommodityResponse>> Create(
        CommodityRequest request,
        CancellationToken cancellationToken)
    {
        var commodity = new Commodity
        {
            Name = request.Name.Trim(),
            Category = request.Category?.Trim(),
            DefaultUnit = request.DefaultUnit.Trim(),
            Description = request.Description?.Trim(),
            IsActive = request.IsActive
        };
        dbContext.Commodities.Add(commodity);
        await dbContext.SaveChangesAsync(cancellationToken);
        var response = ToResponse(commodity);
        return CreatedAtAction(nameof(Get), new { id = commodity.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<ActionResult<CommodityResponse>> Update(
        Guid id,
        CommodityRequest request,
        CancellationToken cancellationToken)
    {
        var commodity = await dbContext.Commodities.FindAsync([id], cancellationToken);
        if (commodity is null)
        {
            return NotFound();
        }

        commodity.Name = request.Name.Trim();
        commodity.Category = request.Category?.Trim();
        commodity.DefaultUnit = request.DefaultUnit.Trim();
        commodity.Description = request.Description?.Trim();
        commodity.IsActive = request.IsActive;
        commodity.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(commodity));
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var commodity = await dbContext.Commodities.FindAsync([id], cancellationToken);
        if (commodity is null)
        {
            return NotFound();
        }

        commodity.IsActive = false;
        commodity.UpdatedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private static CommodityResponse ToResponse(Commodity item) =>
        new(item.Id, item.Name, item.Category, item.DefaultUnit, item.Description, item.IsActive);
}
