using System.ComponentModel.DataAnnotations;

namespace ManaRythuSeva.Api.DTOs;

public sealed class RegisterRequest
{
    [Required, EmailAddress, MaxLength(320)]
    public required string Email { get; init; }

    [Required, MinLength(10), MaxLength(128)]
    public required string Password { get; init; }

    [Required, MaxLength(150)]
    public required string FullName { get; init; }

    [Phone, MaxLength(32)]
    public string? Phone { get; init; }

    [Required, RegularExpression("^(farmer|buyer)$")]
    public required string Role { get; init; }
}

public sealed class LoginRequest
{
    [Required, EmailAddress, MaxLength(320)]
    public required string Email { get; init; }

    [Required]
    public required string Password { get; init; }
}

public sealed record UserResponse(Guid Id, string Email, string FullName, string? Phone, string Role);
public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, UserResponse User);

public sealed class UpdateFarmerProfileRequest
{
    [MaxLength(150)]
    public string? FarmName { get; init; }

    [MaxLength(300)]
    public string? Address { get; init; }

    [MaxLength(100)]
    public string? City { get; init; }

    [MaxLength(100)]
    public string? State { get; init; }

    [MaxLength(20)]
    public string? PostalCode { get; init; }

    [Range(0, 9999999999)]
    public decimal? FarmSizeAcres { get; init; }
}

public sealed record FarmerProfileResponse(
    Guid Id, Guid UserId, string FullName, string? Phone, string? FarmName,
    string? Address, string? City, string? State, string? PostalCode, decimal? FarmSizeAcres);

public sealed class UpdateBuyerProfileRequest
{
    [MaxLength(150)]
    public string? OrganizationName { get; init; }

    [MaxLength(300)]
    public string? Address { get; init; }

    [MaxLength(100)]
    public string? City { get; init; }

    [MaxLength(100)]
    public string? State { get; init; }

    [MaxLength(20)]
    public string? PostalCode { get; init; }

    [MaxLength(50)]
    public string? TaxNumber { get; init; }
}

public sealed record BuyerProfileResponse(
    Guid Id, Guid UserId, string FullName, string? Phone, string? OrganizationName,
    string? Address, string? City, string? State, string? PostalCode, string? TaxNumber);

public sealed class CommodityRequest
{
    [Required, MaxLength(120)]
    public required string Name { get; init; }

    [MaxLength(100)]
    public string? Category { get; init; }

    [Required, MaxLength(30)]
    public required string DefaultUnit { get; init; }

    [MaxLength(1000)]
    public string? Description { get; init; }

    public bool IsActive { get; init; } = true;
}

public sealed record CommodityResponse(
    Guid Id, string Name, string? Category, string DefaultUnit, string? Description, bool IsActive);

public sealed class ListingImageRequest
{
    [Required, Url, MaxLength(2048)]
    public required string ImageUrl { get; init; }

    [MaxLength(300)]
    public string? AltText { get; init; }

    [Range(0, int.MaxValue)]
    public int DisplayOrder { get; init; }

    public bool IsPrimary { get; init; }
}

public sealed class ProductListingRequest : IValidatableObject
{
    [Required]
    public Guid CommodityId { get; init; }

    [Required, MaxLength(200)]
    public required string Title { get; init; }

    [MaxLength(4000)]
    public string? Description { get; init; }

    [Range(typeof(decimal), "0.001", "999999999.999")]
    public decimal Quantity { get; init; }

    [Required, MaxLength(30)]
    public required string Unit { get; init; }

    [Range(typeof(decimal), "0", "9999999999.99")]
    public decimal PricePerUnit { get; init; }

    public DateOnly? AvailableFrom { get; init; }
    public DateOnly? AvailableUntil { get; init; }

    [RegularExpression("^(draft|active|inactive)$")]
    public string Status { get; init; } = "draft";

    public List<ListingImageRequest> Images { get; init; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AvailableFrom.HasValue && AvailableUntil.HasValue && AvailableUntil < AvailableFrom)
        {
            yield return new ValidationResult(
                "AvailableUntil must be on or after AvailableFrom.",
                [nameof(AvailableUntil)]);
        }
    }
}

public sealed record ListingImageResponse(Guid Id, string ImageUrl, string? AltText, int DisplayOrder, bool IsPrimary);
public sealed record ProductListingResponse(
    Guid Id, Guid FarmerId, Guid CommodityId, string CommodityName, string Title, string? Description,
    decimal Quantity, string Unit, decimal PricePerUnit, DateOnly? AvailableFrom, DateOnly? AvailableUntil,
    string Status, IReadOnlyList<ListingImageResponse> Images);

public sealed class CreateOfferRequest
{
    [Range(typeof(decimal), "0.001", "999999999.999")]
    public decimal OfferedQuantity { get; init; }

    [Range(typeof(decimal), "0", "9999999999.99")]
    public decimal OfferedPricePerUnit { get; init; }

    [MaxLength(2000)]
    public string? Message { get; init; }

    public DateTimeOffset? ExpiresAt { get; init; }
}

public sealed class OfferDecisionRequest
{
    [Required, RegularExpression("^(accepted|rejected)$")]
    public required string Status { get; init; }
}

public sealed record BuyerOfferResponse(
    Guid Id, Guid BuyerId, Guid ListingId, string ListingTitle, decimal OfferedQuantity,
    decimal OfferedPricePerUnit, string? Message, string Status, DateTimeOffset? ExpiresAt,
    DateTimeOffset CreatedAt);

public sealed class UpdateOrderStatusRequest
{
    [Required, RegularExpression("^(confirmed|in_transit|delivered|cancelled)$")]
    public required string Status { get; init; }
}

public sealed record OrderItemResponse(
    Guid Id, Guid ListingId, Guid CommodityId, decimal Quantity, string Unit,
    decimal UnitPrice, decimal LineTotal);

public sealed record PurchaseOrderResponse(
    Guid Id, string OrderNumber, Guid BuyerId, Guid FarmerId, string Status, decimal Subtotal,
    string? DeliveryAddress, DateOnly? DeliveryDate, string? Notes,
    DateTimeOffset CreatedAt, IReadOnlyList<OrderItemResponse> Items);
