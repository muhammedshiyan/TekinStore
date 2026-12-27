using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TekinStore.Data;
using TekinStore.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<StoreDb>(o => o.UseSqlServer(builder.Configuration.GetConnectionString("Store")));
builder.Services.Configure<StoreSettings>(builder.Configuration.GetSection("Store"));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<CatalogService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/account/login";
    o.AccessDeniedPath = "/account/login";
    o.Cookie.Name = "tekin.auth";
    o.ExpireTimeSpan = TimeSpan.FromDays(14);
});
builder.Services.AddAuthorizationBuilder().AddPolicy("Admin", p => p.RequireRole("Admin"));

// Stops password guessing and form spam: 10 posts a minute for each address.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("forms", ctx => HttpMethods.IsPost(ctx.Request.Method)
        ? RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("Limits:FormPostsPerMinute", 10), Window = TimeSpan.FromMinutes(1) })
        : RateLimitPartition.GetNoLimiter("reads"));
});

builder.Services.AddRouting(o => o.LowercaseUrls = true);
builder.Services.AddAntiforgery(o => o.HeaderName = "X-CSRF-TOKEN");
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StoreDb>();
    if (app.Configuration.GetValue("Database:AutoMigrate", true)) await db.Database.MigrateAsync();
    if (app.Configuration.GetValue("Database:Seed", true)) await Seed.RunAsync(db, app.Configuration, app.Logger);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error/500");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseHttpsRedirection();
app.Use(async (ctx, next) =>
{
    ctx.Response.Headers.XContentTypeOptions = "nosniff";
    ctx.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    ctx.Response.Headers.XFrameOptions = "SAMEORIGIN";
    await next();
});

// Form values such as "1890.50" are parsed the same way on every server.
var culture = CultureInfo.GetCultureInfo("en-IN");
app.UseRequestLocalization(new RequestLocalizationOptions { DefaultRequestCulture = new(culture), SupportedCultures = [culture], SupportedUICultures = [culture], RequestCultureProviders = [] });

app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
