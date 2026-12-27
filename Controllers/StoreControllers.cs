using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TekinStore.Data;
using TekinStore.Models;
using TekinStore.Services;

namespace TekinStore.Controllers;

public class HomeController(CatalogService catalog, StoreDb db) : Controller
{
    [HttpGet("/")]
    public async Task<IActionResult> Index() => View(await catalog.HomeAsync());

    [HttpGet("/story")] public IActionResult Story() => View();
    [HttpGet("/fitting-guide")] public IActionResult Guide() => View();

    [HttpGet("/policies/{name}")]
    public IActionResult Policy(string name) =>
        name is "privacy" or "returns" or "shipping" or "terms" or "warranty" ? View("Policies/" + name) : NotFound();

    [Route("/error/{code:int}")]
    [IgnoreAntiforgeryToken]
    public IActionResult Error(int code)
    {
        Response.StatusCode = code;
        return View("Error", code);
    }

    [HttpGet("/robots.txt")]
    public IActionResult Robots() => Content($"User-agent: *\nDisallow: /admin\nDisallow: /cart\nDisallow: /checkout\nDisallow: /account\nSitemap: {Request.Scheme}://{Request.Host}/sitemap.xml\n", "text/plain");

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap()
    {
        var root = $"{Request.Scheme}://{Request.Host}";
        var paths = new List<string> { "/", "/shop", "/dealers", "/contact", "/story", "/fitting-guide", "/track-order" };
        paths.AddRange((await db.Categories.Select(c => c.Slug).ToListAsync()).Select(x => "/shop/" + x));
        paths.AddRange((await db.Products.Where(p => p.IsActive).Select(p => p.Slug).ToListAsync()).Select(x => "/products/" + x));
        var xml = new StringBuilder("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
        foreach (var p in paths) xml.Append($"<url><loc>{System.Security.SecurityElement.Escape(root + p)}</loc></url>");
        return Content(xml.Append("</urlset>").ToString(), "application/xml");
    }
}

public class ShopController(CatalogService catalog, StoreDb db) : Controller
{
    [HttpGet("/shop/{category?}")]
    public async Task<IActionResult> Index([FromQuery] ShopQuery query, string? category)
    {
        query.Category = category ?? query.Category;
        var page = await catalog.SearchAsync(query);
        if (category is not null && page.Category is null) return NotFound();
        return View(page);
    }

    [HttpGet("/search")]
    public async Task<IActionResult> Search([FromQuery] ShopQuery query) => View("Index", await catalog.SearchAsync(query));

    [HttpGet("/search/suggest")]
    public async Task<IActionResult> Suggest(string? q)
    {
        ViewData["Query"] = q;
        return PartialView("_Suggestions", string.IsNullOrWhiteSpace(q) ? [] : await catalog.SuggestAsync(q));
    }

    [HttpGet("/products/{slug}")]
    public async Task<IActionResult> Product(string slug, string? finish) => await ProductView(slug, finish, new ReviewForm());

    [HttpPost("/products/{slug}/reviews")]
    [EnableRateLimiting("forms")]
    public async Task<IActionResult> AddReview(string slug, [Bind(Prefix = "Review")] ReviewForm form)
    {
        if (!ModelState.IsValid) return await ProductView(slug, null, form);
        var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive);
        if (product is null) return NotFound();
        if (string.IsNullOrEmpty(form.Website))
        {
            var number = form.OrderNumber?.Trim().ToUpperInvariant();
            var phone = Patterns.NormalisePhone(form.Phone);
            var verified = !string.IsNullOrEmpty(number) && await db.OrderItems.AnyAsync(i =>
                i.Variant!.ProductId == product.Id && db.Orders.Any(o => o.Id == i.OrderId && o.Number == number && o.Phone == phone && o.Status != OrderStatus.Cancelled));
            db.Reviews.Add(new Review { ProductId = product.Id, Name = form.Name.Trim(), Rating = form.Rating, Body = form.Body.Trim(), IsVerified = verified });
            await db.SaveChangesAsync();
        }
        TempData["Notice"] = "Thank you. Your review will appear once we've checked it.";
        return RedirectToAction(nameof(Product), new { slug });
    }

    private async Task<IActionResult> ProductView(string slug, string? finish, ReviewForm form)
    {
        var product = await catalog.FindAsync(slug);
        if (product is null) return NotFound();
        product.Variants = [.. product.Variants.OrderBy(v => v.Id)];
        return View("Product", new ProductPage
        {
            Product = product,
            Selected = product.Variants.FirstOrDefault(v => v.Finish == finish) ?? product.Variants.FirstOrDefault(v => v.Stock > 0) ?? product.Variants[0],
            Related = await catalog.RelatedAsync(product),
            Reviews = await catalog.ReviewsAsync(product.Id),
            Offer = await catalog.OfferAsync(),
            Review = form
        });
    }
}

public class CartController(CartService cart) : Controller
{
    private bool WantsPartial => Request.Headers.XRequestedWith == "fetch";

    [HttpGet("/cart")]
    public async Task<IActionResult> Index() => WantsPartial ? PartialView("_CartBody", await cart.GetAsync()) : View(await cart.GetAsync());

    [HttpPost("/cart/add")]
    public async Task<IActionResult> Add(int variantId, int quantity = 1, bool buyNow = false)
    {
        var message = await cart.AddAsync(variantId, quantity);
        if (buyNow && message is null) return RedirectToAction("Index", "Checkout");
        return await Done(message);
    }

    [HttpPost("/cart/set")]
    public async Task<IActionResult> Set(int variantId, int quantity)
    {
        cart.Set(variantId, quantity);
        return await Done(null);
    }

    [HttpPost("/cart/coupon")]
    public async Task<IActionResult> Coupon(string? code)
    {
        cart.SetCoupon(code);
        return await Done(null);
    }

    private async Task<IActionResult> Done(string? message)
    {
        if (WantsPartial)
        {
            ViewData["Message"] = message;
            return PartialView("_CartBody", await cart.GetAsync());
        }
        if (message is not null) TempData["Notice"] = message;
        return RedirectToAction(nameof(Index));
    }
}

public class CheckoutController(CartService cart, OrderService orders, StoreDb db) : Controller
{
    [HttpGet("/checkout")]
    public async Task<IActionResult> Index()
    {
        var view = await cart.GetAsync();
        if (view.Lines.Count == 0) return RedirectToAction("Index", "Cart");
        var form = new CheckoutForm();
        if (User.Id() is { } id && await db.Users.FindAsync(id) is { } u)
        {
            form.Name = u.Name; form.Email = u.Email; form.Phone = u.Phone ?? "";
            if (await db.Orders.AsNoTracking().Where(o => o.UserId == id).OrderByDescending(o => o.CreatedUtc).FirstOrDefaultAsync() is { } last)
                (form.Phone, form.Address, form.City, form.State, form.Pincode, form.Gstin) = (last.Phone, last.Address, last.City, last.State, last.Pincode, last.Gstin);
        }
        return View(new CheckoutPage { Cart = view, Form = form });
    }

    [HttpPost("/checkout")]
    [EnableRateLimiting("forms")]
    public async Task<IActionResult> Index([Bind(Prefix = "Form")] CheckoutForm form)
    {
        if (ModelState.IsValid)
        {
            var result = await orders.PlaceAsync(form, User.Id());
            if (result.Order is { } order)
            {
                TempData["PlacedOrder"] = order.Number;
                return RedirectToAction(nameof(Placed));
            }
            ModelState.AddModelError("", result.Error!);
        }
        var view = await cart.GetAsync();
        if (view.Lines.Count == 0) return RedirectToAction("Index", "Cart");
        return View(new CheckoutPage { Cart = view, Form = form });
    }

    /// <summary>The order number travels in TempData, not the URL, so nobody can open another person's order by guessing.</summary>
    [HttpGet("/order-placed")]
    public async Task<IActionResult> Placed()
    {
        if (TempData.Peek("PlacedOrder") is not string number) return RedirectToAction("Index", "Home");
        var order = await db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Number == number);
        return order is null ? RedirectToAction("Index", "Home") : View(order);
    }
}

public class TrackController(StoreDb db) : Controller
{
    [HttpGet("/track-order")]
    public IActionResult Index() => View(new TrackPage());

    [HttpPost("/track-order")]
    [EnableRateLimiting("forms")]
    public async Task<IActionResult> Index([Bind(Prefix = "Form")] TrackForm form)
    {
        if (!ModelState.IsValid) return View(new TrackPage { Form = form });
        var number = form.Number.Trim().TrimStart('#').ToUpperInvariant();
        var phone = Patterns.NormalisePhone(form.Phone);
        var order = await db.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.Events).AsSplitQuery()
            .FirstOrDefaultAsync(o => o.Number == number && o.Phone == phone);
        return View(new TrackPage { Form = form, Order = order, NotFound = order is null });
    }
}

public class EnquiryController(StoreDb db) : Controller
{
    [HttpGet("/contact")] public IActionResult Contact(string? about) => View(new EnquiryForm { Kind = about == "warranty" ? EnquiryKind.Warranty : EnquiryKind.General });
    [HttpGet("/dealers")] public IActionResult Dealers() => View(new EnquiryForm { Kind = EnquiryKind.DealerQuote });

    [HttpPost("/contact")]
    [EnableRateLimiting("forms")]
    public Task<IActionResult> Contact(EnquiryForm form)
    {
        if (form.Kind == EnquiryKind.DealerQuote) form.Kind = EnquiryKind.General;
        return Save(form, "Contact", "Message sent. We'll call you back on the number you gave.");
    }

    [HttpPost("/dealers")]
    [EnableRateLimiting("forms")]
    public Task<IActionResult> Dealers(EnquiryForm form)
    {
        form.Kind = EnquiryKind.DealerQuote;
        return Save(form, "Dealers", "Enquiry sent. We'll call you back with a dealer rate.");
    }

    private async Task<IActionResult> Save(EnquiryForm f, string view, string thanks)
    {
        if (!ModelState.IsValid) return View(view, f);
        if (string.IsNullOrEmpty(f.Website))
        {
            db.Enquiries.Add(new Enquiry
            {
                Kind = f.Kind, Name = f.Name.Trim(), Phone = Patterns.NormalisePhone(f.Phone), Email = f.Email, Business = f.Business,
                BusinessType = f.BusinessType, Quantity = f.Quantity, OrderNumber = f.OrderNumber, Message = f.Message.Trim()
            });
            await db.SaveChangesAsync();
        }
        TempData["Notice"] = thanks;
        return RedirectToAction(view);
    }
}
