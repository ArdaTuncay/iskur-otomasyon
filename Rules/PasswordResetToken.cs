using System.Security.Cryptography;
using IskurOtomasyon.Models;
using Microsoft.AspNetCore.DataProtection;

namespace IskurOtomasyon.Rules;

// "Şifremi unuttum" bağlantısındaki değer. ASP.NET Core'un Data Protection özelliğiyle şifrelenir ve 30 dakika geçerlidir.
// İçinde kullanıcı numarası (Id) ve şifre hash'inin son 16 karakteri var: şifre değişince hash değişir, bağlantı
// da geçersiz olur (tek kullanımlık). Veritabanında tablo gerekmez (QR token'ı gibi).
public class PasswordResetToken
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);
    private readonly ITimeLimitedDataProtector _protector;

    public PasswordResetToken(IDataProtectionProvider provider)
    {
        _protector = provider.CreateProtector("PasswordReset").ToTimeLimitedDataProtector();
    }

    public string Create(User user)
    {
        return _protector.Protect($"{user.Id}:{Stamp(user)}", Lifetime);
    }

    // Değer çözülebiliyor, süresi dolmamış ve şifre o günden beri değişmemişse true
    public bool IsValidFor(string? token, User user)
    {
        return ReadUserId(token) == user.Id && _protector.Unprotect(token!).EndsWith(":" + Stamp(user));
    }

    // Değerin içindeki kullanıcı numarası; değer bozuk ya da süresi dolmuşsa null
    public int? ReadUserId(string? token)
    {
        if (string.IsNullOrEmpty(token)) return null;
        try
        {
            var text = _protector.Unprotect(token);
            return int.Parse(text.Split(':')[0]);
        }
        catch (CryptographicException)
        {
            return null;
        }
    }

    private static string Stamp(User user)
    {
        return user.PasswordHash[^16..];
    }
}
