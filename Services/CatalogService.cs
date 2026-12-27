using Microsoft.EntityFrameworkCore;
using TekinStore.Data;
using TekinStore.Models;

namespace TekinStore.Services;

public class CatalogService(StoreDb db)
{
    public const int PageSize = 12;

    private IQueryable<Product> Active => db.Products.AsNoTracking().Where(p => p.IsActive && p.Variants.Any());

    private static IQueryable<Product> WithCardData(IQueryable<Product> q) =>
        q.Include(p => p.Variants).Include(p => p.Images).Include(p => p.Category).AsSplitQuery();

    public async Task<ShopPage> SearchAsync(ShopQuery f)
    {
        var categories = await db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
        var q = Active;
        if (!string.IsNullOrEmpty(f.Category)) q = q.Where(p => p.Category.Slug == f.Category);
        foreach (var term in Terms(f.Q)) q = q.Where(p => p.Name.Contains(term) || p.Tagline.Contains(term) || p.Category.Name.Contains(term));
        if (!string.IsNullOrEmpty(f.Finish)) q = q.Where(p => p.Variants.Any(v => v.Finish == f.Finish));
        if (f.InStock != f.OutOfStock)
            q = f.InStock ? q.Where(p => p.Variants.Any(v => v.Stock > 0)) : q.Where(p => p.Variants.All(v => v.Stock == 0));
        if (f.Deals) q = q.Where(p => p.Variants.Any(v => v.Mrp > v.Price));
        if (f.Min is { } min) q = q.Where(p => p.Variants.Max(v => v.Price) >= min);
        if (f.Max is { } max) q = q.Where(p => p.Variants.Min(v => v.Price) <= max);

        q = f.Sort switch
        {
            "price-asc" => q.OrderBy(p => p.Variants.Min(v => v.Price)).ThenBy(p => p.Id),
            "price-desc" => q.OrderByDescending(p => p.Variants.Min(v => v.Price)).ThenBy(p => p.Id),
            "name" => q.OrderBy(p => p.Name).ThenBy(p => p.Id),
            "name-desc" => q.OrderByDescending(p => p.Name).ThenBy(p => p.Id),
            "newest" => q.OrderByDescending(p => p.CreatedUtc).ThenByDescending(p => p.Id),
            "oldest" => q.OrderBy(p => p.CreatedUtc).ThenBy(p => p.Id),
            "best-selling" => q.OrderByDescending(p => db.OrderItems.Where(i => i.Variant!.ProductId == p.Id).Sum(i => (int?)i.Quantity) ?? 0).ThenBy(p => p.SortOrder).ThenBy(p => p.Id),
            _ => q.OrderBy(p => p.SortOrder).ThenBy(p => p.Id),
        };

        var total = await q.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        f.Page = Math.Clamp(f.Page, 1, pages);
        return new ShopPage
        {
            Query = f, Categories = categories, Category = categories.FirstOrDefault(c => c.Slug == f.Category),
            Products = await WithCardData(q.Skip((f.Page - 1) * PageSize).Take(PageSize)).ToListAsync(),
            Total = total, Pages = pages,
            HighestPrice = await db.Variants.Where(v => v.Product.IsActive).MaxAsync(v => (decimal?)v.Price) ?? 0
        };
    }

    public Task<List<Product>> SuggestAsync(string text)
    {
        var q = Active;
        foreach (var term in Terms(text)) q = q.Where(p => p.Name.Contains(term) || p.Tagline.Contains(term) || p.Category.Name.Contains(term));
        return WithCardData(q.OrderBy(p => p.SortOrder).ThenBy(p => p.Id).Take(5)).ToListAsync();
    }

    public async Task<HomePage> HomeAsync()
    {
        var all = WithCardData(Active.OrderBy(p => p.SortOrder).ThenBy(p => p.Id));
        return new HomePage
        {
            Categories = await db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync(),
            Featured = await all.Where(p => p.IsFeatured).Take(8).ToListAsync(),
            Spotlight = await all.Where(p => p.IsSpotlight).Take(3).ToListAsync(),
            Packs = await all.Where(p => p.PackQuantity > 1).Take(4).ToListAsync(),
            Reviews = await db.Reviews.AsNoTracking().Include(r => r.Product).Where(r => r.IsApproved && r.Rating >= 1).OrderByDescending(r => r.CreatedUtc).Take(6).ToListAsync(),
            Offer = await OfferAsync()
        };
    }

    public Task<Product?> FindAsync(string slug) => WithCardData(Active).FirstOrDefaultAsync(p => p.Slug == slug);

    public Task<List<Review>> ReviewsAsync(int productId) =>
        db.Reviews.AsNoTracking().Where(r => r.ProductId == productId && r.IsApproved).OrderByDescending(r => r.CreatedUtc).ToListAsync();

    public Task<List<Product>> RelatedAsync(Product p) =>
        WithCardData(Active.Where(x => x.Id != p.Id).OrderBy(x => x.LeverStyle == p.LeverStyle ? 0 : 1).ThenBy(x => x.CategoryId == p.CategoryId ? 0 : 1).ThenBy(x => x.SortOrder).ThenBy(x => x.Id).Take(4)).ToListAsync();

    /// <summary>The best current code, shown on the home and product pages.</summary>
    public Task<Coupon?> OfferAsync()
    {
        var now = DateTime.UtcNow;
        return db.Coupons.AsNoTracking().Where(c => c.IsActive && (c.ExpiresUtc == null || c.ExpiresUtc > now)).OrderByDescending(c => c.PercentOff).ThenBy(c => c.Id).FirstOrDefaultAsync();
    }

    private static string[] Terms(string? q) => (q ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(5).ToArray();
}
