using System.Security.Claims;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Obis;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace IskurOtomasyon.Controllers;

// Giriş ve çıkış. Giriş doğruysa tarayıcıya kimlik bilgisini taşıyan bir cookie verilir
// (cookie authentication: kullanıcı her istekte şifre girmeden, bu cookie ile tanınır).
// Kayıtlı modda şifre bizim veritabanımızdaki hash'le, OBİS'li modda OBİS'te doğrulanır (Obis/ObisLogin.cs).
public class AccountController : Controller
{
    // Şifreleri hash'lemek ve doğrulamak için seed'de kullandığımız aynı sınıf
    private static readonly PasswordHasher<User> Hasher = new();
    private static readonly string DummyHash = Hasher.HashPassword(new User(), "dummy");

    private readonly AppDbContext _db;
    private readonly AuthMode _mode;
    private readonly IObisClient _obis;

    public AccountController(AppDbContext db, AuthMode mode, IObisClient obis)
    {
        _db = db;
        _mode = mode;
        _obis = obis;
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

        User? user;
        if (_mode.IsObis)
        {
            var obisResult = await ObisLogin.CheckAsync(_db, _obis, model.Role, loginNo, password);
            ViewData["Error"] = obisResult.Error;
            user = obisResult.User;
        }
        else
        {
            user = await CheckLocalPasswordAsync(model.Role, loginNo, password);
            if (user == null) ViewData["Error"] = "Numara veya şifre hatalı";   // numara mı şifre mi yanlış, söylenmez
        }
        if (user == null) return View(model);

        await SignInUser(user);

        // Girişsiz açılan sayfaya dönülür, ama sadece bu sitenin kendi adreslerine (başka siteye yönlendirme açığı olmasın)
        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }
        return RedirectToAction("Index", "Home");   // Home, rolüne uygun sayfaya yönlendirir
    }

    // Kayıtlı mod: şifre veritabanındaki hash'le doğrulanır. Kullanıcı bulunamasa bile bir doğrulama yapılır:
    // yanıt süresinden numaranın kayıtlı olup olmadığı anlaşılmasın. "Personel" sekmesi üç personel rolünü arar.
    private async Task<User?> CheckLocalPasswordAsync(UserRole tab, string loginNo, string password)
    {
        var user = await UserLookup.FindAsync(_db, tab, loginNo);
        var passwordHash = user?.PasswordHash ?? DummyHash;
        var result = Hasher.VerifyHashedPassword(user ?? new User(), passwordHash, password);
        if (user == null || result == PasswordVerificationResult.Failed) return null;
        return user;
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
        // Yan menünün altındaki rol yazısı için (ör. "Birim Yetkilisi · Bilgisayar Mühendisliği"); sadece gösterilir
        if (user.Department != null) claims.Add(new("Department", user.Department.Name));
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }
}
