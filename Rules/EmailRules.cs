using System.Net.Mail;

namespace IskurOtomasyon.Rules;

// E-posta biçim kuralı: öğrenci ve personel formları aynı kuralı kullanır (en fazla 100 karakter, geçerli adres).
public static class EmailRules
{
    public const int MaxLength = 100;

    public static bool IsValid(string email)
    {
        return email.Length <= MaxLength && MailAddress.TryCreate(email, out _);
    }
}
