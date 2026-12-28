namespace ManaRythuSeva.Api.Models;

public static class AppRoles
{
    public const string Farmer = "farmer";
    public const string Buyer = "buyer";
    public const string Admin = "admin";
}

public sealed class AppUser
{
    public Guid Id { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public required string FullName { get; set; }
    public string? Phone { get; set; }
    public required string Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class FarmerProfile
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string? FarmName { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public decimal? FarmSizeAcres { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class BuyerProfile
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string? OrganizationName { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PostalCode { get; set; }
    public string? TaxNumber { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class Commodity
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Category { get; set; }
    public required string DefaultUnit { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class ProductListing
{
    public Guid Id { get; set; }
    public Guid FarmerId { get; set; }
    public Guid CommodityId { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public decimal Quantity { get; set; }
    public required string Unit { get; set; }
    public decimal PricePerUnit { get; set; }
    public DateOnly? AvailableFrom { get; set; }
    public DateOnly? AvailableUntil { get; set; }
    public string Status { get; set; } = "draft";
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class ListingImage
{
    public Guid Id { get; set; }
    public Guid ListingId { get; set; }
    public required string ImageUrl { get; set; }
    public string? AltText { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsPrimary { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class BuyerOffer
{
    public Guid Id { get; set; }
    public Guid BuyerId { get; set; }
    public Guid ListingId { get; set; }
    public decimal OfferedQuantity { get; set; }
    public decimal OfferedPricePerUnit { get; set; }
    public string? Message { get; set; }
    public string Status { get; set; } = "pending";
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class PurchaseOrder
{
    public Guid Id { get; set; }
    public Guid BuyerId { get; set; }
    public Guid FarmerId { get; set; }
    public Guid? AcceptedOfferId { get; set; }
    public required string OrderNumber { get; set; }
    public string Status { get; set; } = "pending";
    public decimal Subtotal { get; set; }
    public string? DeliveryAddress { get; set; }
    public DateOnly? DeliveryDate { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class OrderItem
{
    public Guid Id { get; set; }
    public Guid PurchaseOrderId { get; set; }
    public Guid ListingId { get; set; }
    public Guid CommodityId { get; set; }
    public decimal Quantity { get; set; }
    public required string Unit { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
