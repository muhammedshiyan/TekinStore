using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TekinStore.Data;
using TekinStore.Models;

namespace TekinStore.Services;

/// <summary>Keeps variant ids and quantities in an encrypted cookie. Prices are always read from the database.</summary>
public class CartService(IHttpContextAccessor http, IDataProtectionProvider protection, StoreDb db, IOptionsSnapshot<StoreSettings> settings)
{
    private const string CookieName = "tekin.cart";
    public const int MaxPerLine = 50;
    private const int MaxLines = 30;

    private readonly IDataProtector _protector = protection.CreateProtector("cart.v1");
    private State? _state;

    private class State
    {
        public Dictionary<int, int> Items { get; set; } = [];
        public string? Coupon { get; set; }
    }

    private State Current => _state ??= Read();

    /// <summary>Cheap count for the header, with no database call.</summary>
    public int Count => Current.Items.Values.Sum();

    private State Read()
    {
        var raw = http.HttpContext?.Request.Cookies[CookieName];
        if (string.IsNullOrEmpty(raw)) return new State();
        try { return JsonSerializer.Deserialize<State>(_protector.Unprotect(raw)) ?? new State(); }
        catch (Exception e) when (e is System.Security.Cryptography.CryptographicException or JsonException) { return new State(); }
    }

    private void Save()
    {
        var ctx = http.HttpContext!;
        ctx.Response.Cookies.Append(CookieName, _protector.Protect(JsonSerializer.Serialize(Current)), new CookieOptions
        {
            HttpOnly = true, IsEssential = true, SameSite = SameSiteMode.Lax, Secure = ctx.Request.IsHttps, MaxAge = TimeSpan.FromDays(30)
        });
    }

    /// <summary>Adds to the cart. Returns a message when the full amount could not be added.</summary>
    public async Task<string?> AddAsync(int variantId, int quantity)
    {
        var stock = await db.Variants.Where(v => v.Id == variantId && v.Product.IsActive).Select(v => (int?)v.Stock).FirstOrDefaultAsync();
        if (stock is null) return "That product is no longer available.";
        if (stock == 0) return "That finish is out of stock.";
        var have = Current.Items.GetValueOrDefault(variantId);
        if (have == 0 && Current.Items.Count >= MaxLines) return "Your cart is full. Send us a dealer enquiry for larger orders.";
        var limit = Math.Min(MaxPerLine, stock.Value);
        var want = have + Math.Clamp(quantity, 1, MaxPerLine);
        Current.Items[variantId] = Math.Min(want, limit);
        Save();
        return want > limit ? $"We can only add {limit} of these online. Send us a dealer enquiry for more." : null;
    }

    public void Set(int variantId, int quantity)
    {
        if (!Current.Items.ContainsKey(variantId)) return;
        if (quantity <= 0) Current.Items.Remove(variantId);
        else Current.Items[variantId] = Math.Min(quantity, MaxPerLine);
        Save();
    }

    public void SetCoupon(string? code)
    {
        Current.Coupon = string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant()[..Math.Min(30, code.Trim().Length)];
        Save();
    }

    public void Clear()
    {
        _state = new State();
        Save();
    }

    public async Task<CartView> GetAsync()
    {
        var lines = new List<CartLine>();
        if (Current.Items.Count > 0)
        {
            var ids = Current.Items.Keys.ToList();
            var variants = await db.Variants.AsNoTracking().Include(v => v.Product).ThenInclude(p => p.Images)
                .Where(v => ids.Contains(v.Id) && v.Product.IsActive).ToListAsync();
            var changed = false;
            foreach (var id in ids)
            {
                var v = variants.FirstOrDefault(x => x.Id == id);
                var quantity = v is null ? 0 : Math.Min(Current.Items[id], v.Stock);
                if (quantity != Current.Items[id]) { changed = true; if (quantity == 0) Current.Items.Remove(id); else Current.Items[id] = quantity; }
                if (quantity > 0) lines.Add(new CartLine(v!, quantity));
            }
            if (changed) Save();
        }

        var subtotal = lines.Sum(l => l.Total);
        Coupon? coupon = null;
        string? message = null;
        if (Current.Coupon is { } code && lines.Count > 0)
        {
            var now = DateTime.UtcNow;
            coupon = await db.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.Code == code && c.IsActive && (c.ExpiresUtc == null || c.ExpiresUtc > now));
            if (coupon is null) message = $"{code} is not a current offer code.";
            else if (subtotal < coupon.MinSubtotal) { message = $"{code} needs an order of {India.Rupees(coupon.MinSubtotal)} or more."; coupon = null; }
        }

        var s = settings.Value;
        return new CartView
        {
            Lines = lines, Coupon = coupon, CouponMessage = message,
            Shipping = lines.Count == 0 || subtotal >= s.FreeDeliveryAbove ? 0 : s.DeliveryCharge
        };
    }
}
