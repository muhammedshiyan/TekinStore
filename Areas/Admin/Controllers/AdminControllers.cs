using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TekinStore.Data;
using TekinStore.Models;
using TekinStore.Services;

namespace TekinStore.Areas.Admin.Controllers;

[Area("Admin"), Authorize(Policy = "Admin")]
public abstract class AdminController : Controller
{
    protected IActionResult Saved(string message, string action, object? values = null)
    {
        TempData["Notice"] = message;
        return RedirectToAction(action, values);
    }
}

public class DashboardPage
{
    public int ToConfirm { get; init; }
    public int ToDispatch { get; init; }
    public int Reviews { get; init; }
    public int Enquiries { get; init; }
    public decimal Sales30 { get; init; }
    public int Orders30 { get; init; }
    public required List<Order> Recent { get; init; }
    public required List<ProductVariant> LowStock { get; init; }
}

public class DashboardController(StoreDb db) : AdminController
{
    [HttpGet("/admin")]
    public async Task<IActionResult> Index()
    {
        var since = DateTime.UtcNow.AddDays(-30);
        var recent30 = db.Orders.Where(o => o.CreatedUtc >= since && o.Status != OrderStatus.Cancelled);
        return View(new DashboardPage
        {
            ToConfirm = await db.Orders.CountAsync(o => o.Status == OrderStatus.Placed),
            ToDispatch = await db.Orders.CountAsync(o => o.Status == OrderStatus.Confirmed),
            Reviews = await db.Reviews.CountAsync(r => !r.IsApproved),
            Enquiries = await db.Enquiries.CountAsync(e => !e.IsHandled),
            Sales30 = await recent30.SumAsync(o => (decimal?)o.Total) ?? 0,
            Orders30 = await recent30.CountAsync(),
            Recent = await db.Orders.AsNoTracking().OrderByDescending(o => o.CreatedUtc).Take(8).ToListAsync(),
            LowStock = await db.Variants.AsNoTracking().Include(v => v.Product).Where(v => v.Stock <= 5 && v.Product.IsActive).OrderBy(v => v.Stock).ThenBy(v => v.Id).Take(8).ToListAsync()
        });
    }
}

public class OrdersController(StoreDb db, OrderService orders) : AdminController
{
    [HttpGet("/admin/orders")]
    public async Task<IActionResult> Index(OrderStatus? status, string? q)
    {
        var list = db.Orders.AsNoTracking();
        if (status is { } s) list = list.Where(o => o.Status == s);
        if (!string.IsNullOrWhiteSpace(q)) { var t = q.Trim(); list = list.Where(o => o.Number.Contains(t) || o.Name.Contains(t) || o.Phone.Contains(t)); }
        ViewData["Status"] = status;
        ViewData["Q"] = q;
        return View(await list.OrderByDescending(o => o.CreatedUtc).Take(200).ToListAsync());
    }

    [HttpGet("/admin/orders/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var order = await db.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Events).AsSplitQuery().FirstOrDefaultAsync(o => o.Id == id);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost("/admin/orders/{id:int}")]
    public async Task<IActionResult> Update(int id, OrderStatus status, string? courier, string? trackingNumber, string? note)
    {
        var error = await orders.UpdateAsync(id, status, courier, trackingNumber, note);
        return Saved(error ?? "Order updated. The customer sees this on the tracking page.", nameof(Details), new { id });
    }
}

public class ProductForm
{
    public int Id { get; set; }
    [Required, MaxLength(120)] public string Name { get; set; } = "";
    [MaxLength(120), RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$", ErrorMessage = "Use small letters, numbers and dashes.")] public string? Slug { get; set; }
    [Required, MaxLength(200)] public string Tagline { get; set; } = "";
    [Required, MaxLength(4000)] public string Description { get; set; } = "";
    [Range(1, int.MaxValue, ErrorMessage = "Choose a category.")] public int CategoryId { get; set; }
    [Required] public string LeverStyle { get; set; } = "falcon";
    [Required] public string Keyhole { get; set; } = "euro";
    [Range(1, 1000)] public int PackQuantity { get; set; } = 1;
    [MaxLength(60)] public string? PlateSize { get; set; }
    [MaxLength(60)] public string? Backset { get; set; }
    [MaxLength(60)] public string? DoorThickness { get; set; }
    [MaxLength(30)] public string? Badge { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsSpotlight { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public List<VariantRow> Variants { get; set; } = [];
    public List<IFormFile> Photos { get; set; } = [];
    public List<int> RemoveImages { get; set; } = [];

    public class VariantRow
    {
        public string Finish { get; set; } = "";
        public bool Use { get; set; }
        [MaxLength(40)] public string? Sku { get; set; }
        [Range(0, 9999999)] public decimal Price { get; set; }
        [Range(0, 9999999)] public decimal Mrp { get; set; }
        [Range(0, 1000000)] public int Stock { get; set; }
    }
}

public class ProductsController(StoreDb db, IWebHostEnvironment env) : AdminController
{
    private const long MaxPhoto = 6 * 1024 * 1024;

    [HttpGet("/admin/products")]
    public async Task<IActionResult> Index() =>
        View(await db.Products.AsNoTracking().Include(p => p.Category).Include(p => p.Variants).Include(p => p.Images).AsSplitQuery().OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync());

    [HttpGet("/admin/products/new")]
    public Task<IActionResult> Create() => Form(new ProductForm());

    [HttpGet("/admin/products/{id:int}")]
    public async Task<IActionResult> Edit(int id)
    {
        var p = await db.Products.AsNoTracking().Include(x => x.Variants).FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        return await Form(new ProductForm
        {
            Id = p.Id, Name = p.Name, Slug = p.Slug, Tagline = p.Tagline, Description = p.Description, CategoryId = p.CategoryId, LeverStyle = p.LeverStyle,
            Keyhole = p.Keyhole, PackQuantity = p.PackQuantity, PlateSize = p.PlateSize, Backset = p.Backset, DoorThickness = p.DoorThickness, Badge = p.Badge,
            IsFeatured = p.IsFeatured, IsSpotlight = p.IsSpotlight, IsActive = p.IsActive, SortOrder = p.SortOrder,
            Variants = p.Variants.Select(v => new ProductForm.VariantRow { Finish = v.Finish, Use = true, Sku = v.Sku, Price = v.Price, Mrp = v.Mrp, Stock = v.Stock }).ToList()
        });
    }

    [HttpPost("/admin/products/save")]
    [RequestSizeLimit(40 * 1024 * 1024)]
    public async Task<IActionResult> Save(ProductForm f)
    {
        f.Slug = string.IsNullOrWhiteSpace(f.Slug) ? Regex.Replace(f.Name?.ToLowerInvariant() ?? "", "[^a-z0-9]+", "-").Trim('-') : f.Slug;
        var rows = f.Variants.Where(v => v.Use && Finishes.All.ContainsKey(v.Finish)).ToList();
        if (rows.Count == 0) ModelState.AddModelError("", "Turn on at least one finish.");
        foreach (var r in rows)
        {
            if (r.Price <= 0) ModelState.AddModelError("", $"{Finishes.Name(r.Finish)} needs a price.");
            if (r.Mrp < r.Price) r.Mrp = r.Price;
            if (string.IsNullOrWhiteSpace(r.Sku)) r.Sku = $"{f.Slug}-{r.Finish}".ToUpperInvariant();
            if (r.Sku.Length > 40) r.Sku = r.Sku[..40];
            var sku = r.Sku;
            if (await db.Variants.AnyAsync(v => v.Sku == sku && v.ProductId != f.Id)) ModelState.AddModelError("", $"Another product already uses the code {sku}.");
        }
        if (rows.Select(r => r.Sku!.ToUpperInvariant()).Distinct().Count() < rows.Count) ModelState.AddModelError("", "Each finish needs its own code.");
        if (await db.Products.AnyAsync(p => p.Slug == f.Slug && p.Id != f.Id)) ModelState.AddModelError(nameof(f.Slug), "Another product already uses this web address.");
        if (!await db.Categories.AnyAsync(c => c.Id == f.CategoryId)) ModelState.AddModelError(nameof(f.CategoryId), "Choose a category.");

        var photos = new List<(IFormFile File, string Ext)>();
        foreach (var file in f.Photos.Where(x => x.Length > 0))
        {
            var ext = file.Length > MaxPhoto ? null : await ImageTypeAsync(file);
            if (ext is null) ModelState.AddModelError(nameof(f.Photos), $"{file.FileName} must be a JPG, PNG or WebP photo under 6 MB.");
            else photos.Add((file, ext));
        }
        if (!ModelState.IsValid) return await Form(f);

        Product? p;
        if (f.Id == 0) db.Products.Add(p = new Product());
        else p = await db.Products.Include(x => x.Variants).Include(x => x.Images).AsSplitQuery().FirstOrDefaultAsync(x => x.Id == f.Id);
        if (p is null) return NotFound();

        p.Name = f.Name!.Trim(); p.Slug = f.Slug!; p.Tagline = f.Tagline; p.Description = f.Description; p.CategoryId = f.CategoryId; p.LeverStyle = f.LeverStyle;
        p.Keyhole = f.Keyhole; p.PackQuantity = f.PackQuantity; p.PlateSize = f.PlateSize; p.Backset = f.Backset; p.DoorThickness = f.DoorThickness; p.Badge = f.Badge;
        p.IsFeatured = f.IsFeatured; p.IsSpotlight = f.IsSpotlight; p.IsActive = f.IsActive; p.SortOrder = f.SortOrder;

        p.Variants.RemoveAll(v => rows.All(r => r.Finish != v.Finish));
        foreach (var r in rows)
        {
            var v = p.Variants.FirstOrDefault(x => x.Finish == r.Finish);
            if (v is null) p.Variants.Add(v = new ProductVariant { Finish = r.Finish });
            v.Sku = r.Sku!.ToUpperInvariant(); v.Price = r.Price; v.Mrp = r.Mrp; v.Stock = r.Stock;
        }

        var folder = Path.Combine(env.WebRootPath, "uploads");
        Directory.CreateDirectory(folder);
        var removed = p.Images.Where(i => f.RemoveImages.Contains(i.Id)).ToList();
        foreach (var image in removed) p.Images.Remove(image);
        var next = p.Images.Select(i => i.SortOrder).DefaultIfEmpty(0).Max();
        foreach (var (file, ext) in photos)
        {
            var name = Guid.NewGuid().ToString("N") + ext;
            await using (var stream = System.IO.File.Create(Path.Combine(folder, name))) await file.CopyToAsync(stream);
            p.Images.Add(new ProductImage { Path = "/uploads/" + name, Alt = p.Name, SortOrder = ++next });
        }
        await db.SaveChangesAsync();
        foreach (var image in removed) System.IO.File.Delete(Path.Combine(folder, Path.GetFileName(image.Path)));
        return Saved($"{p.Name} saved.", nameof(Edit), new { id = p.Id });
    }

    private async Task<IActionResult> Form(ProductForm f)
    {
        f.Variants = Finishes.All.Keys.Select(k => f.Variants.FirstOrDefault(v => v.Finish == k) ?? new ProductForm.VariantRow { Finish = k }).ToList();
        ViewData["Categories"] = await db.Categories.AsNoTracking().OrderBy(c => c.SortOrder).ToListAsync();
        ViewData["Images"] = await db.ProductImages.AsNoTracking().Where(i => i.ProductId == f.Id).OrderBy(i => i.SortOrder).ToListAsync();
        return View("Edit", f);
    }

    /// <summary>Reads the first bytes, because a file name can say anything.</summary>
    private static async Task<string?> ImageTypeAsync(IFormFile file)
    {
        var b = new byte[12];
        await using var s = file.OpenReadStream();
        if (await s.ReadAtLeastAsync(b, 12, throwOnEndOfStream: false) < 12) return null;
        if (b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
        if (b.AsSpan(0, 4).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47 })) return ".png";
        if (b.AsSpan(0, 4).SequenceEqual("RIFF"u8) && b.AsSpan(8, 4).SequenceEqual("WEBP"u8)) return ".webp";
        return null;
    }
}

public class ReviewsController(StoreDb db) : AdminController
{
    [HttpGet("/admin/reviews")]
    public async Task<IActionResult> Index() => View(await db.Reviews.AsNoTracking().Include(r => r.Product).OrderBy(r => r.IsApproved).ThenByDescending(r => r.CreatedUtc).Take(200).ToListAsync());

    [HttpPost("/admin/reviews/{id:int}")]
    public async Task<IActionResult> Decide(int id, string decision)
    {
        var review = await db.Reviews.FindAsync(id);
        if (review is null) return NotFound();
        if (decision == "delete") db.Reviews.Remove(review); else review.IsApproved = decision == "approve";
        await db.SaveChangesAsync();
        return Saved(decision switch { "delete" => "Review deleted.", "approve" => "Review is now on the site.", _ => "Review hidden." }, nameof(Index));
    }
}

public class EnquiriesController(StoreDb db) : AdminController
{
    [HttpGet("/admin/enquiries")]
    public async Task<IActionResult> Index() => View(await db.Enquiries.AsNoTracking().OrderBy(e => e.IsHandled).ThenByDescending(e => e.CreatedUtc).Take(200).ToListAsync());

    [HttpPost("/admin/enquiries/{id:int}")]
    public async Task<IActionResult> Handle(int id, bool handled)
    {
        var e = await db.Enquiries.FindAsync(id);
        if (e is null) return NotFound();
        e.IsHandled = handled;
        await db.SaveChangesAsync();
        return Saved(handled ? "Marked as done." : "Moved back to open.", nameof(Index));
    }
}

public class CouponsController(StoreDb db) : AdminController
{
    [HttpGet("/admin/coupons")]
    public async Task<IActionResult> Index() => View(await db.Coupons.AsNoTracking().OrderByDescending(c => c.IsActive).ThenBy(c => c.Code).ToListAsync());

    [HttpPost("/admin/coupons")]
    public async Task<IActionResult> Create(Coupon c)
    {
        c.Id = 0;
        c.Code = (c.Code ?? "").Trim().ToUpperInvariant();
        if (!ModelState.IsValid) return Saved("Check the code and the percentage (1 to 90).", nameof(Index));
        if (await db.Coupons.AnyAsync(x => x.Code == c.Code)) return Saved($"{c.Code} already exists.", nameof(Index));
        // The form gives an Indian calendar date. The code works until the end of that day.
        if (c.ExpiresUtc is { } day) c.ExpiresUtc = DateTime.SpecifyKind(day.Date.AddDays(1).AddHours(-5.5), DateTimeKind.Utc);
        c.IsActive = true;
        db.Coupons.Add(c);
        await db.SaveChangesAsync();
        return Saved($"{c.Code} is live.", nameof(Index));
    }

    [HttpPost("/admin/coupons/{id:int}")]
    public async Task<IActionResult> Toggle(int id)
    {
        var c = await db.Coupons.FindAsync(id);
        if (c is null) return NotFound();
        c.IsActive = !c.IsActive;
        await db.SaveChangesAsync();
        return Saved(c.IsActive ? $"{c.Code} is live." : $"{c.Code} is off.", nameof(Index));
    }
}
