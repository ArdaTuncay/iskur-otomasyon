using System.Net.Mail;

namespace IskurOtomasyon.Rules;

// E-posta kuralları: öğrenci ve personel formları aynı kuralı kullanır (en fazla 100 karakter, geçerli adres).
public static class EmailRules
{
    public const int MaxLength = 100;

    public static bool IsValid(string email)
    {
        return email.Length <= MaxLength && MailAddress.TryCreate(email, out _);
    }

    // Formdan gelen adresi kaydetmeye hazırlar: boşsa null (e-posta isteğe bağlı), değilse baştaki/sondaki boşluklar silinir
    public static string? Clean(string? email)
    {
        return string.IsNullOrWhiteSpace(email) ? null : email.Trim();
    }
}
