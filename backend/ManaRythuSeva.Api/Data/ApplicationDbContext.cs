using System.Text;
using ManaRythuSeva.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ManaRythuSeva.Api.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<FarmerProfile> FarmerProfiles => Set<FarmerProfile>();
    public DbSet<BuyerProfile> BuyerProfiles => Set<BuyerProfile>();
    public DbSet<Commodity> Commodities => Set<Commodity>();
    public DbSet<ProductListing> ProductListings => Set<ProductListing>();
    public DbSet<ListingImage> ListingImages => Set<ListingImage>();
    public DbSet<BuyerOffer> BuyerOffers => Set<BuyerOffer>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>().ToTable("app_users");
        modelBuilder.Entity<FarmerProfile>().ToTable("farmer_profiles");
        modelBuilder.Entity<BuyerProfile>().ToTable("buyer_profiles");
        modelBuilder.Entity<Commodity>().ToTable("commodities");
        modelBuilder.Entity<ProductListing>().ToTable("product_listings");
        modelBuilder.Entity<ListingImage>().ToTable("listing_images");
        modelBuilder.Entity<BuyerOffer>().ToTable("buyer_offers");
        modelBuilder.Entity<PurchaseOrder>().ToTable("purchase_orders");
        modelBuilder.Entity<OrderItem>().ToTable("order_items");

        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(ToSnakeCase(property.Name));
            }
        }

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.Property(user => user.Email).IsRequired();
            entity.HasIndex(user => user.Email).IsUnique();
            entity.Property(user => user.PasswordHash).IsRequired();
            entity.Property(user => user.FullName).IsRequired();
            entity.Property(user => user.Role).IsRequired();
            entity.Property(user => user.IsActive).HasDefaultValue(true);
            entity.Property(user => user.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(user => user.UpdatedAt).HasDefaultValueSql("now()");
        });

        modelBuilder.Entity<FarmerProfile>(entity =>
        {
            entity.HasKey(profile => profile.Id);
            entity.Property(profile => profile.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.HasIndex(profile => profile.UserId).IsUnique();
            entity.Property(profile => profile.FarmSizeAcres).HasPrecision(12, 2);
            entity.Property(profile => profile.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(profile => profile.UpdatedAt).HasDefaultValueSql("now()");
            entity.HasOne<AppUser>().WithOne()
                .HasForeignKey<FarmerProfile>(profile => profile.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BuyerProfile>(entity =>
        {
            entity.HasKey(profile => profile.Id);
            entity.Property(profile => profile.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.HasIndex(profile => profile.UserId).IsUnique();
            entity.Property(profile => profile.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(profile => profile.UpdatedAt).HasDefaultValueSql("now()");
            entity.HasOne<AppUser>().WithOne()
                .HasForeignKey<BuyerProfile>(profile => profile.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Commodity>(entity =>
        {
            entity.HasKey(commodity => commodity.Id);
            entity.Property(commodity => commodity.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.HasIndex(commodity => commodity.Name).IsUnique();
            entity.Property(commodity => commodity.Name).IsRequired();
            entity.Property(commodity => commodity.DefaultUnit).IsRequired();
            entity.Property(commodity => commodity.IsActive).HasDefaultValue(true);
            entity.Property(commodity => commodity.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(commodity => commodity.UpdatedAt).HasDefaultValueSql("now()");
        });

        modelBuilder.Entity<ProductListing>(entity =>
        {
            entity.HasKey(listing => listing.Id);
            entity.Property(listing => listing.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.Property(listing => listing.Title).IsRequired();
            entity.Property(listing => listing.Quantity).HasPrecision(12, 3);
            entity.Property(listing => listing.Unit).IsRequired();
            entity.Property(listing => listing.PricePerUnit).HasPrecision(12, 2);
            entity.Property(listing => listing.Status).HasDefaultValue("draft");
            entity.Property(listing => listing.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(listing => listing.UpdatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(listing => listing.FarmerId);
            entity.HasIndex(listing => listing.CommodityId);
            entity.HasIndex(listing => listing.Status);
            entity.HasOne<FarmerProfile>().WithMany()
                .HasForeignKey(listing => listing.FarmerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Commodity>().WithMany()
                .HasForeignKey(listing => listing.CommodityId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ListingImage>(entity =>
        {
            entity.HasKey(image => image.Id);
            entity.Property(image => image.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.Property(image => image.ImageUrl).IsRequired();
            entity.Property(image => image.DisplayOrder).HasDefaultValue(0);
            entity.Property(image => image.IsPrimary).HasDefaultValue(false);
            entity.Property(image => image.CreatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(image => image.ListingId);
            entity.HasOne<ProductListing>().WithMany()
                .HasForeignKey(image => image.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BuyerOffer>(entity =>
        {
            entity.HasKey(offer => offer.Id);
            entity.Property(offer => offer.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.Property(offer => offer.OfferedQuantity).HasPrecision(12, 3);
            entity.Property(offer => offer.OfferedPricePerUnit).HasPrecision(12, 2);
            entity.Property(offer => offer.Status).HasDefaultValue("pending");
            entity.Property(offer => offer.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(offer => offer.UpdatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(offer => offer.BuyerId);
            entity.HasIndex(offer => offer.ListingId);
            entity.HasIndex(offer => offer.Status);
            entity.HasOne<BuyerProfile>().WithMany()
                .HasForeignKey(offer => offer.BuyerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductListing>().WithMany()
                .HasForeignKey(offer => offer.ListingId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PurchaseOrder>(entity =>
        {
            entity.HasKey(order => order.Id);
            entity.Property(order => order.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.HasIndex(order => order.AcceptedOfferId).IsUnique();
            entity.HasIndex(order => order.OrderNumber).IsUnique();
            entity.Property(order => order.OrderNumber).IsRequired();
            entity.Property(order => order.Status).HasDefaultValue("pending");
            entity.Property(order => order.Subtotal).HasPrecision(12, 2);
            entity.Property(order => order.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(order => order.UpdatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(order => order.BuyerId);
            entity.HasIndex(order => order.FarmerId);
            entity.HasIndex(order => order.Status);
            entity.HasOne<BuyerProfile>().WithMany()
                .HasForeignKey(order => order.BuyerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<FarmerProfile>().WithMany()
                .HasForeignKey(order => order.FarmerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<BuyerOffer>().WithOne()
                .HasForeignKey<PurchaseOrder>(order => order.AcceptedOfferId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Id).HasDefaultValueSql("gen_random_uuid()");
            entity.Property(item => item.Quantity).HasPrecision(12, 3);
            entity.Property(item => item.Unit).IsRequired();
            entity.Property(item => item.UnitPrice).HasPrecision(12, 2);
            entity.Property(item => item.LineTotal).HasPrecision(12, 2);
            entity.Property(item => item.CreatedAt).HasDefaultValueSql("now()");
            entity.HasIndex(item => item.PurchaseOrderId);
            entity.HasOne<PurchaseOrder>().WithMany()
                .HasForeignKey(item => item.PurchaseOrderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<ProductListing>().WithMany()
                .HasForeignKey(item => item.ListingId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Commodity>().WithMany()
                .HasForeignKey(item => item.CommodityId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static string ToSnakeCase(string name)
    {
        var result = new StringBuilder(name.Length + 5);
        for (var index = 0; index < name.Length; index++)
        {
            if (char.IsUpper(name[index]) && index > 0)
            {
                result.Append('_');
            }

            result.Append(char.ToLowerInvariant(name[index]));
        }

        return result.ToString();
    }
}
