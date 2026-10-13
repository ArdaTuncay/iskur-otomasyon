using System.Net.Mail;
using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Personelin öğrenci ekleme / düzenleme formunun kuralları. Hata varsa mesajı, yoksa null verir.
// Numaranın başka öğrencide olup olmadığı veritabanına bakmayı gerektirdiği için controller'da kontrol edilir.
public static class StudentFormRules
{
    public const int MaxNameLength = 100;
    public const int MaxLoginNoLength = 20;

    public static string? Validate(string? fullName, string? loginNo, string? email, EducationType educationType)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return "Ad soyad zorunludur.";
        if (fullName.Trim().Length > MaxNameLength) return $"Ad soyad en fazla {MaxNameLength} karakter olabilir.";

        if (string.IsNullOrWhiteSpace(loginNo)) return "Öğrenci numarası zorunludur.";
        var number = loginNo.Trim();
        if (number.Length > MaxLoginNoLength || !number.All(char.IsAsciiDigit))
        {
            return $"Öğrenci numarası sadece rakamlardan oluşmalı (en fazla {MaxLoginNoLength}).";
        }

        // E-posta isteğe bağlı; yazıldıysa geçerli bir adres olmalı (bildirimler ve şifre yenileme buraya gider)
        if (!string.IsNullOrWhiteSpace(email))
        {
            var address = email.Trim();
            if (address.Length > 100 || !MailAddress.TryCreate(address, out _)) return "E-posta adresi geçersiz.";
        }

        if (!Enum.IsDefined(educationType)) return "Öğrenim türünü seçin.";
        return null;
    }
}
