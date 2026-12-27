using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TekinStore.Models;

namespace TekinStore.Data;

/// <summary>
/// Fills an empty database. Falcon, Titan, Zeeta and Kaval are Tekin's own model names.
/// Prices, MRPs, stock, finishes, pack sizes and the coupon are SAMPLES: change them in /admin.
/// </summary>
public static class Seed
{
    public static async Task RunAsync(StoreDb db, IConfiguration config, ILogger log)
    {
        if (!await db.Categories.AnyAsync())
        {
            var main = new Category { Name = "Main door locks", Slug = "main-door", SortOrder = 1, Blurb = "Mortise handle sets with a euro profile cylinder for the front door." };
            var room = new Category { Name = "Bedroom locks", Slug = "bedroom", SortOrder = 2, Blurb = "Mortise handle sets for bedrooms, offices and inside doors." };
            var pack = new Category { Name = "Project packs", Slug = "project-packs", SortOrder = 3, Blurb = "Matching sets for builders, door makers and whole-home fit-outs." };

            db.Categories.AddRange(main, room, pack);
            db.Products.AddRange(
                P(main, "Falcon", "falcon", "euro", 1, "A blade lever with a polished twist at the neck.",
                    "Falcon has a flat, brushed lever that turns into a polished facet where it meets the plate. It sits on a long stainless steel plate with four fixing screws and takes a euro profile cylinder.",
                    1890, 2650, ["steel", "black"], 40, 1, "New", true, true),
                P(main, "Titan", "titan", "euro", 1, "A broad strap lever with a full, rounded grip.",
                    "Titan is the widest lever in the range, with a rounded end and a flat brushed face. It sits on a long stainless steel plate and takes a euro profile cylinder.",
                    1690, 2350, ["steel", "black", "graphite"], 40, 2, null, true, true),
                P(main, "Kaval", "kaval", "euro", 1, "A tapered lever on a solid round boss.",
                    "Kaval has a straight, tapered lever that narrows towards the tip. It sits on a long stainless steel plate and takes a euro profile cylinder.",
                    1490, 2090, ["black", "steel"], 40, 3, null, true, true),
                P(room, "Zeeta", "zeeta", "lever", 1, "A slim, grooved lever with a traditional key.",
                    "Zeeta is a square-ended lever with two fine grooves along its length. It uses a traditional key, which suits bedrooms and inside doors.",
                    1290, 1790, ["graphite", "steel", "antique"], 60, 4, null, true, false),
                P(pack, "Falcon pack of 5", "falcon", "euro", 5, "Five matching Falcon sets.",
                    "Five complete Falcon handle sets in one finish, for doors that should match.",
                    8990, 13250, ["steel", "black"], 12, 5, "Pack", false, false),
                P(pack, "Titan pack of 5", "titan", "euro", 5, "Five matching Titan sets.",
                    "Five complete Titan handle sets in one finish, for doors that should match.",
                    7990, 11750, ["steel", "graphite"], 12, 6, "Pack", false, false),
                P(pack, "Kaval pack of 10", "kaval", "euro", 10, "Ten matching Kaval sets.",
                    "Ten complete Kaval handle sets in one finish, for flats, offices and door workshops.",
                    13900, 20900, ["black", "steel"], 8, 7, "Pack", false, false),
                P(pack, "Zeeta pack of 10", "zeeta", "lever", 10, "Ten matching Zeeta sets.",
                    "Ten complete Zeeta handle sets in one finish, for every bedroom on the project.",
                    11900, 17900, ["graphite", "antique"], 8, 8, "Pack", false, false));

            db.Coupons.Add(new Coupon { Code = "TEKIN5", PercentOff = 5, MinSubtotal = 0 });
            await db.SaveChangesAsync();
        }

        if (!await db.Users.AnyAsync(u => u.IsAdmin))
        {
            var email = (config["Admin:Email"] ?? "admin@tekin.local").Trim().ToLowerInvariant();
            var password = config["Admin:Password"];
            var generated = string.IsNullOrWhiteSpace(password);
            if (generated) password = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();

            var admin = new AppUser { Email = email, Name = "Store admin", IsAdmin = true };
            admin.PasswordHash = new PasswordHasher<AppUser>().HashPassword(admin, password!);
            db.Users.Add(admin);
            await db.SaveChangesAsync();
            if (generated) log.LogWarning("Admin account created. Sign in at /account/login with {Email} and password {Password}. This is shown once.", email, password);
        }
    }

    private static Product P(Category category, string name, string lever, string keyhole, int pack, string tagline, string description,
        decimal price, decimal mrp, string[] finishes, int stock, int order, string? badge, bool featured, bool spotlight) => new()
    {
        Category = category, Name = name, Slug = name.ToLowerInvariant().Replace(' ', '-'), Tagline = tagline, Description = description,
        LeverStyle = lever, Keyhole = keyhole, PackQuantity = pack, SortOrder = order, Badge = badge, IsFeatured = featured, IsSpotlight = spotlight,
        Variants = finishes.Select(f => new ProductVariant
        {
            Finish = f, Price = price, Mrp = mrp, Stock = stock,
            Sku = $"TK-{lever[..3]}-{f[..2]}{(pack > 1 ? $"-{pack}" : "")}".ToUpperInvariant()
        }).ToList()
    };
}
