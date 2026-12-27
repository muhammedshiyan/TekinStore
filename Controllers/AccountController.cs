using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TekinStore.Data;
using TekinStore.Models;

namespace TekinStore.Controllers;

public static class UserExtensions
{
    public static int? Id(this ClaimsPrincipal user) => int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}

[EnableRateLimiting("forms")]
public class AccountController(StoreDb db) : Controller
{
    private static readonly PasswordHasher<AppUser> Hasher = new();
    private static readonly string DummyHash = Hasher.HashPassword(new AppUser(), Guid.NewGuid().ToString());

    [HttpGet("/account"), Authorize]
    public async Task<IActionResult> Index()
    {
        var id = User.Id();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) { await HttpContext.SignOutAsync(); return RedirectToAction(nameof(Login)); }
        ViewData["Orders"] = await db.Orders.AsNoTracking().Include(o => o.Items).Where(o => o.UserId == id).OrderByDescending(o => o.CreatedUtc).ToListAsync();
        return View(user);
    }

    [HttpGet("/account/login")]
    public IActionResult Login(string? returnUrl) => View(new LoginForm { ReturnUrl = returnUrl });

    [HttpPost("/account/login")]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var email = form.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        // Hash even when there is no such account, so the response time gives nothing away.
        var ok = Hasher.VerifyHashedPassword(user ?? new AppUser(), user?.PasswordHash ?? DummyHash, form.Password) != PasswordVerificationResult.Failed;
        if (user is null || !ok)
        {
            ModelState.AddModelError("", "That email and password don't match.");
            return View(form);
        }
        await SignInAsync(user);
        if (Url.IsLocalUrl(form.ReturnUrl)) return LocalRedirect(form.ReturnUrl!);
        return Redirect(user.IsAdmin ? "/admin" : "/account");
    }

    [HttpGet("/account/register")]
    public IActionResult Register() => View(new RegisterForm());

    [HttpPost("/account/register")]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        var email = form.Email?.Trim().ToLowerInvariant() ?? "";
        if (ModelState.IsValid && await db.Users.AnyAsync(u => u.Email == email))
            ModelState.AddModelError(nameof(form.Email), "There's already an account with this email. Sign in instead.");
        if (!ModelState.IsValid) return View(form);
        var user = new AppUser { Name = form.Name.Trim(), Email = email, Phone = string.IsNullOrWhiteSpace(form.Phone) ? null : Patterns.NormalisePhone(form.Phone) };
        user.PasswordHash = Hasher.HashPassword(user, form.Password);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        await SignInAsync(user);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/account/logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    private Task SignInAsync(AppUser u)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, u.Id.ToString()), new(ClaimTypes.Name, u.Name) };
        if (u.IsAdmin) claims.Add(new(ClaimTypes.Role, "Admin"));
        return HttpContext.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
    }
}
