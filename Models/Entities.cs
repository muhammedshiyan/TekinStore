using System.ComponentModel.DataAnnotations;

namespace TekinStore.Models;

public enum OrderStatus { Placed, Confirmed, Dispatched, Delivered, Cancelled }
public enum PaymentMethod { CashOnDelivery, BankOrUpi }
public enum EnquiryKind { General, DealerQuote, Warranty }

public class Category
{
    public int Id { get; set; }
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    [Required, MaxLength(80)] public string Slug { get; set; } = "";
    [MaxLength(240)] public string Blurb { get; set; } = "";
    public int SortOrder { get; set; }
    public List<Product> Products { get; set; } = [];
}

public class Product
{
    public int Id { get; set; }
    [Required, MaxLength(120)] public string Name { get; set; } = "";
    [Required, MaxLength(120)] public string Slug { get; set; } = "";
    [MaxLength(200)] public string Tagline { get; set; } = "";
    [MaxLength(4000)] public string Description { get; set; } = "";
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    /// <summary>Lever shape used by the built-in drawing when no photo is uploaded: falcon, titan, zeeta, kaval.</summary>
    [Required, MaxLength(20)] public string LeverStyle { get; set; } = "falcon";
    /// <summary>euro (cylinder) or lever (traditional key).</summary>
    [Required, MaxLength(20)] public string Keyhole { get; set; } = "euro";
    public int PackQuantity { get; set; } = 1;

    // Shown on the product page only when filled in.
    [MaxLength(60)] public string? PlateSize { get; set; }
    [MaxLength(60)] public string? Backset { get; set; }
    [MaxLength(60)] public string? DoorThickness { get; set; }

    [MaxLength(30)] public string? Badge { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsSpotlight { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    public List<ProductVariant> Variants { get; set; } = [];
    public List<ProductImage> Images { get; set; } = [];
    public List<Review> Reviews { get; set; } = [];
}

public class ProductVariant
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    /// <summary>Key into <see cref="Finishes"/>.</summary>
    [Required, MaxLength(20)] public string Finish { get; set; } = "steel";
    [Required, MaxLength(40)] public string Sku { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Mrp { get; set; }
    public int Stock { get; set; }

    public int PercentOff => Mrp > Price && Mrp > 0 ? (int)Math.Round((Mrp - Price) / Mrp * 100) : 0;
}

public class ProductImage
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    [Required, MaxLength(200)] public string Path { get; set; } = "";
    [MaxLength(200)] public string Alt { get; set; } = "";
    public int SortOrder { get; set; }
}

public class Coupon
{
    public int Id { get; set; }
    [Required, MaxLength(30)] public string Code { get; set; } = "";
    [Range(1, 90)] public int PercentOff { get; set; }
    [Range(0, 1000000)] public decimal MinSubtotal { get; set; }
    public DateTime? ExpiresUtc { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Order
{
    public int Id { get; set; }
    [Required, MaxLength(20)] public string Number { get; set; } = "";
    public int? UserId { get; set; }
    public AppUser? User { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [Required, MaxLength(15)] public string Phone { get; set; } = "";
    [MaxLength(200)] public string? Email { get; set; }
    [Required, MaxLength(200)] public string Address { get; set; } = "";
    [Required, MaxLength(80)] public string City { get; set; } = "";
    [Required, MaxLength(60)] public string State { get; set; } = "";
    [Required, MaxLength(6)] public string Pincode { get; set; } = "";
    [MaxLength(15)] public string? Gstin { get; set; }
    [MaxLength(500)] public string? Notes { get; set; }
    public PaymentMethod Payment { get; set; }
    public OrderStatus Status { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Shipping { get; set; }
    public decimal Total { get; set; }
    [MaxLength(30)] public string? CouponCode { get; set; }
    [MaxLength(60)] public string? Courier { get; set; }
    [MaxLength(60)] public string? TrackingNumber { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public List<OrderItem> Items { get; set; } = [];
    public List<OrderEvent> Events { get; set; } = [];
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int? VariantId { get; set; }
    public ProductVariant? Variant { get; set; }
    // Copied at purchase time so later catalogue edits never change an old order.
    [Required, MaxLength(120)] public string ProductName { get; set; } = "";
    [Required, MaxLength(40)] public string FinishName { get; set; } = "";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
}

public class OrderEvent
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public OrderStatus Status { get; set; }
    [MaxLength(300)] public string? Note { get; set; }
    public DateTime AtUtc { get; set; } = DateTime.UtcNow;
}

public class Review
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    [Range(1, 5)] public int Rating { get; set; }
    [Required, MaxLength(1000)] public string Body { get; set; } = "";
    public bool IsApproved { get; set; }
    /// <summary>True when the review came with an order number and phone that match an order for this product.</summary>
    public bool IsVerified { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public class Enquiry
{
    public int Id { get; set; }
    public EnquiryKind Kind { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [Required, MaxLength(15)] public string Phone { get; set; } = "";
    [MaxLength(200)] public string? Email { get; set; }
    [MaxLength(120)] public string? Business { get; set; }
    [MaxLength(60)] public string? BusinessType { get; set; }
    [MaxLength(60)] public string? Quantity { get; set; }
    [MaxLength(20)] public string? OrderNumber { get; set; }
    [Required, MaxLength(2000)] public string Message { get; set; } = "";
    public bool IsHandled { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public class AppUser
{
    public int Id { get; set; }
    [Required, MaxLength(200)] public string Email { get; set; } = "";
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(15)] public string? Phone { get; set; }
    [Required, MaxLength(400)] public string PasswordHash { get; set; } = "";
    public bool IsAdmin { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}

public static class Finishes
{
    public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>
    {
        ["steel"] = "Satin steel",
        ["black"] = "Matt black",
        ["graphite"] = "Graphite",
        ["antique"] = "Antique brass",
    };
    public static string Name(string key) => All.TryGetValue(key, out var n) ? n : key;
}
