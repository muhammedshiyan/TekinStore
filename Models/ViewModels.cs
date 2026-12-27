namespace TekinStore.Models;

public record LockArt(string Style, string Keyhole, string Finish, int Pack = 1, string? Crop = null, string? Label = null);

public class ShopQuery
{
    public string? Category { get; set; }
    public string? Q { get; set; }
    public string? Finish { get; set; }
    public bool InStock { get; set; }
    public bool OutOfStock { get; set; }
    public bool Deals { get; set; }
    public decimal? Min { get; set; }
    public decimal? Max { get; set; }
    public string Sort { get; set; } = "featured";
    public int Page { get; set; } = 1;
}

public class ShopPage
{
    public required ShopQuery Query { get; init; }
    public required List<Product> Products { get; init; }
    public required List<Category> Categories { get; init; }
    public Category? Category { get; init; }
    public int Total { get; init; }
    public int Pages { get; init; }
    public decimal HighestPrice { get; init; }
}

public class HomePage
{
    public required List<Category> Categories { get; init; }
    public required List<Product> Featured { get; init; }
    public required List<Product> Spotlight { get; init; }
    public required List<Product> Packs { get; init; }
    public required List<Review> Reviews { get; init; }
    public Coupon? Offer { get; init; }
}

public class ProductPage
{
    public required Product Product { get; init; }
    public required ProductVariant Selected { get; init; }
    public required List<Product> Related { get; init; }
    public required List<Review> Reviews { get; init; }
    public Coupon? Offer { get; init; }
    public ReviewForm Review { get; init; } = new();
    public double Average => Reviews.Count == 0 ? 0 : Reviews.Average(r => r.Rating);
}

public record CartLine(ProductVariant Variant, int Quantity)
{
    public decimal Total => Variant.Price * Quantity;
}

public class CartView
{
    public List<CartLine> Lines { get; init; } = [];
    public Coupon? Coupon { get; init; }
    public string? CouponMessage { get; init; }
    public int Count => Lines.Sum(l => l.Quantity);
    public decimal Subtotal => Lines.Sum(l => l.Total);
    public decimal Saved => Lines.Sum(l => Math.Max(0, l.Variant.Mrp - l.Variant.Price) * l.Quantity);
    public decimal Discount => Coupon is null ? 0 : Math.Round(Subtotal * Coupon.PercentOff / 100m, 0, MidpointRounding.AwayFromZero);
    public decimal Shipping { get; init; }
    public decimal Total => Subtotal - Discount + Shipping;
}

public class CheckoutPage
{
    public required CartView Cart { get; init; }
    public required CheckoutForm Form { get; init; }
}

public class TrackPage
{
    public TrackForm Form { get; init; } = new();
    public Order? Order { get; init; }
    public bool NotFound { get; init; }
}
