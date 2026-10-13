using System.Security.Claims;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// "Şifre değiştir" (/Account/ChangePassword): giriş yapmış öğrenci ya da personel mevcut şifresini girip yenisini
// belirler. Tasarımda yok, kullanıcı onayıyla eklendi. Yeni şifre kuralı PasswordRules'ta ("Yeni şifre" ile aynı).
[Authorize]
[Route("Account/ChangePassword")]
public class PasswordChangeController : Controller
{
    private readonly AppDbContext _db;

    public PasswordChangeController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public IActionResult Index()
    {
        return View(new ChangePasswordViewModel { Saved = TempData["PasswordChanged"] != null });
    }

    // Mevcut şifre tahmin edilmesin diye giriş gibi deneme sınırı var (Program.cs'teki "login" kuralı)
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Index(ChangePasswordViewModel model)
    {
        // Kullanıcı formdan değil, giriş yapan kişinin cookie'sinden bulunur
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await _db.Users.FirstAsync(u => u.Id == userId);
        var hasher = new PasswordHasher<User>();

        string? error;
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, model.CurrentPassword ?? "") == PasswordVerificationResult.Failed)
        {
            error = "Mevcut şifre hatalı.";
        }
        else
        {
            error = PasswordRules.ValidateNew(model.NewPassword, model.NewPasswordRepeat);
            if (error == null && model.NewPassword == model.CurrentPassword) error = "Yeni şifre mevcut şifreyle aynı olamaz.";
        }
        if (error != null) return View(new ChangePasswordViewModel { Error = error });   // şifre alanları boş döner

        // Hash değişince daha önce gönderilmiş "Şifremi unuttum" bağlantıları da geçersiz olur
        user.PasswordHash = hasher.HashPassword(user, model.NewPassword!);
        _db.AuditLogs.Add(new AuditLog { UserId = user.Id, Action = "Şifre değiştirme", Detail = $"{user.FullName} şifresini değiştirdi" });
        await _db.SaveChangesAsync();

        TempData["PasswordChanged"] = true;
        return RedirectToAction("Index");
    }
}
