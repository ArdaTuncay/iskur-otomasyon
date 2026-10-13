using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// "Şifremi unuttum": numara girilir, kayıtlı e-postaya 30 dakika geçerli bir bağlantı yazılır (MailSender),
// bağlantıdan yeni şifre belirlenir. Bağlantının değeri PasswordResetToken'dadır; tablo gerekmez.
// İki POST da giriş gibi deneme sınırına tabidir (Program.cs'teki "login" kuralı).
[Route("Account")]
public class PasswordResetController : Controller
{
    public const int MinPasswordLength = 8;
    private readonly AppDbContext _db;
    private readonly MailSender _mail;
    private readonly PasswordResetToken _tokens;

    // IDataProtectionProvider: ASP.NET Core'un şifreleme servisi (antiforgery ve cookie de bunu kullanır)
    public PasswordResetController(AppDbContext db, IConfiguration config, IWebHostEnvironment env, IDataProtectionProvider protection)
    {
        _db = db;
        _mail = new MailSender(config, env.ContentRootPath);
        _tokens = new PasswordResetToken(protection);
    }

    [HttpGet("ForgotPassword")]
    public IActionResult Forgot()
    {
        return View(new ForgotPasswordViewModel());
    }

    // Numara kayıtlı olsun olmasın aynı mesaj gösterilir: sayfadan hangi numaraların kayıtlı olduğu öğrenilemesin
    [HttpPost("ForgotPassword")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Forgot(ForgotPasswordViewModel model)
    {
        var loginNo = model.LoginNo?.Trim() ?? "";
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Role == model.Role && u.LoginNo == loginNo);
        if (user != null)
        {
            var link = Url.Action("Reset", "PasswordReset", new { token = _tokens.Create(user) }, Request.Scheme);
            await _mail.SendAsync(user.Email, "Şifre yenileme bağlantısı",
                $"Merhaba {user.FirstName},\n\nYeni şifre belirlemek için bağlantı (30 dakika geçerli):\n{link}\n\n" +
                "Bu isteği siz yapmadıysanız bu e-postayı dikkate almayın.\n\nİŞKUR Öğrenci Çalışma Takip Sistemi");
        }
        return View(new ForgotPasswordViewModel { Role = model.Role, Sent = true });
    }

    [HttpGet("ResetPassword")]
    public async Task<IActionResult> Reset(string? token)
    {
        var user = await FindUserAsync(token);
        return View(new ResetPasswordViewModel { Token = token, TokenValid = user != null });
    }

    [HttpPost("ResetPassword")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Reset(ResetPasswordViewModel model)
    {
        var user = await FindUserAsync(model.Token);
        if (user == null) return View(new ResetPasswordViewModel { TokenValid = false });

        model.TokenValid = true;
        if ((model.Password ?? "").Length < MinPasswordLength) model.Error = $"Şifre en az {MinPasswordLength} karakter olmalı.";
        else if (model.Password != model.PasswordRepeat) model.Error = "İki şifre aynı değil.";
        if (model.Error != null) return View(model);

        // Hash değişince aynı bağlantı bir daha kullanılamaz
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, model.Password!);
        _db.AuditLogs.Add(new AuditLog { UserId = user.Id, Action = "Şifre yenileme", Detail = $"{user.FullName} şifresini e-posta bağlantısıyla yeniledi" });
        await _db.SaveChangesAsync();

        TempData["LoginNotice"] = "Şifreniz değiştirildi. Yeni şifrenizle giriş yapabilirsiniz.";
        return RedirectToAction("Login", "Account");
    }

    // Bağlantı geçerliyse kullanıcısı, değilse (bozuk, süresi dolmuş ya da zaten kullanılmış) null
    private async Task<User?> FindUserAsync(string? token)
    {
        var userId = _tokens.ReadUserId(token);
        if (userId == null) return null;
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        return user != null && _tokens.IsValidFor(token, user) ? user : null;
    }
}
