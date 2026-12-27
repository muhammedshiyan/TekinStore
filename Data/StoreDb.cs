using Microsoft.EntityFrameworkCore;
using TekinStore.Models;

namespace TekinStore.Data;

public class StoreDb(DbContextOptions<StoreDb> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductVariant> Variants => Set<ProductVariant>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderEvent> OrderEvents => Set<OrderEvent>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Enquiry> Enquiries => Set<Enquiry>();
    public DbSet<AppUser> Users => Set<AppUser>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c) =>
        c.Properties<decimal>().HavePrecision(12, 2);

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Category>().HasIndex(x => x.Slug).IsUnique();
        b.Entity<Product>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => new { x.IsActive, x.SortOrder });
            e.HasOne(x => x.Category).WithMany(x => x.Products).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<ProductVariant>(e =>
        {
            e.HasIndex(x => x.Sku).IsUnique();
            e.HasIndex(x => new { x.ProductId, x.Finish }).IsUnique();
            e.ToTable("ProductVariants", t =>
            {
                t.HasCheckConstraint("CK_ProductVariants_Stock", "[Stock] >= 0");
                t.HasCheckConstraint("CK_ProductVariants_Price", "[Price] >= 0");
            });
        });
        b.Entity<Coupon>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Order>(e =>
        {
            e.HasIndex(x => x.Number).IsUnique();
            e.HasIndex(x => x.CreatedUtc);
            e.HasOne(x => x.User).WithMany().OnDelete(DeleteBehavior.SetNull);
        });
        b.Entity<OrderItem>().HasOne(x => x.Variant).WithMany().HasForeignKey(x => x.VariantId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Review>().HasIndex(x => new { x.ProductId, x.IsApproved });
        b.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
    }
}
