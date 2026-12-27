namespace TekinStore.Services;

/// <summary>Everything about the business that is not in the database. Edit it in appsettings.json under "Store".</summary>
public class StoreSettings
{
    public string Name { get; set; } = "Tekin";
    public string LegalName { get; set; } = "Tekin Hardware & Interio";
    public string Phone { get; set; } = "";
    /// <summary>Digits only with country code, for example 919447679166.</summary>
    public string WhatsApp { get; set; } = "";
    public string? Email { get; set; }
    public string Address { get; set; } = "";
    public string? MapUrl { get; set; }
    public string? Gstin { get; set; }
    /// <summary>Shows a notice that prices and stock are samples. Turn off before you open the shop.</summary>
    public bool DemoMode { get; set; } = true;
    public decimal FreeDeliveryAbove { get; set; }
    public decimal DeliveryCharge { get; set; }
    public int WarrantyYears { get; set; } = 4;
    public string[] Announcements { get; set; } = [];
    public string[] TransportPartners { get; set; } = [];
    public Link[] Social { get; set; } = [];
    public Link[] Marketplaces { get; set; } = [];
    public Link[] FeaturedIn { get; set; } = [];
    public Link[] Reels { get; set; } = [];
    public PromoSettings Promo { get; set; } = new();

    public string WhatsAppLink(string text) => $"https://wa.me/{WhatsApp}?text={Uri.EscapeDataString(text)}";
    public string TelLink => "tel:" + new string(Phone.Where(c => char.IsAsciiDigit(c) || c == '+').ToArray());

    public class Link
    {
        public string Name { get; set; } = "";
        public string Url { get; set; } = "";
    }

    public class PromoSettings
    {
        public string Title { get; set; } = "";
        public string Text { get; set; } = "";
        public DateOnly? EndsOn { get; set; }
        public bool IsLive => Title.Length > 0 && (EndsOn is null || EndsOn >= India.Today);
    }
}

public static class India
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
    private static readonly System.Globalization.CultureInfo Culture = System.Globalization.CultureInfo.GetCultureInfo("en-IN");
    public static DateOnly Today => DateOnly.FromDateTime(Local(DateTime.UtcNow));
    public static DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);
    public static string Stamp(DateTime utc) => Local(utc).ToString("d MMM yyyy, h:mm tt", System.Globalization.CultureInfo.InvariantCulture);
    public static string Rupees(decimal v) => "₹" + v.ToString(v == Math.Truncate(v) ? "N0" : "N2", Culture);
}
