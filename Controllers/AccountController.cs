using System.Security.Claims;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Giriş ve çıkış. Giriş doğruysa tarayıcıya kimlik bilgisini taşıyan bir cookie verilir
// (cookie authentication: kullanıcı her istekte şifre girmeden, bu cookie ile tanınır).
public class AccountController : Controller
{
    // Şifreleri hash'lemek ve doğrulamak için seed'de kullandığımız aynı sınıf
    private static readonly PasswordHasher<User> Hasher = new();
    private static readonly string DummyHash = Hasher.HashPassword(new User(), "dummy");

    private readonly AppDbContext _db;

    public AccountController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    // ValidateAntiForgeryToken (antiforgery): formdaki gizli rastgele değeri kontrol eder.
    // Başka bir sitenin bizim adımıza sahte form göndermesini engeller.
    // EnableRateLimiting: aynı IP'den dakikada en fazla 10 deneme (Program.cs'teki "login" kuralı).
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        var loginNo = model.LoginNo?.Trim() ?? "";
        var password = model.Password ?? "";

        var user = await UserLookup.FindAsync(_db, model.Role, loginNo);   // "Personel" sekmesi üç personel rolünü arar

        // Kullanıcı bulunamasa bile bir şifre doğrulaması yapılır: yanıt süresinden numaranın kayıtlı olup olmadığı anlaşılmasın
        var passwordHash = user?.PasswordHash ?? DummyHash;
        var result = Hasher.VerifyHashedPassword(user ?? new User(), passwordHash, password);

        if (user == null || result == PasswordVerificationResult.Failed)
        {
            // Numara mı şifre mi yanlış olduğunu söylemiyoruz, tek mesaj
            ViewData["Error"] = "Numara veya şifre hatalı";
            return View(model);
        }

        await SignInUser(user);

        // Girişsiz açılan sayfaya dönülür, ama sadece bu sitenin kendi adreslerine (başka siteye yönlendirme açığı olmasın)
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }
        return RedirectToAction("Index", "Home");   // Home, rolüne uygun sayfaya yönlendirir
    }

    // Çıkış POST ile yapılır: bir bağlantıya tıklatılarak (GET) kullanıcı istemeden çıkarılamasın
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }

    // Claim: kimlik hakkında tek satırlık bilgi (kimsin, adın ne, rolün ne).
    // [Authorize(Roles = ...)] rol kontrolünü cookie'deki bu claim'lere bakarak yapar.
    private async Task SignInUser(User user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role.ToString())
        };
        // Yan menünün altındaki rol yazısı için (ör. "Bölüm Başkanı · Bilgisayar Mühendisliği"); sadece gösterilir
        if (user.Department != null) claims.Add(new("Department", user.Department.Name));
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
}
