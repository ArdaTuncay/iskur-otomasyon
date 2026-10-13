namespace IskurOtomasyon.Rules;

// Yeni şifre kuralı. "Yeni şifre" (Şifremi unuttum bağlantısı) ve "Şifre değiştir" sayfaları aynı kuralı kullanır.
public static class PasswordRules
{
    public const int MinLength = 8;

    // Hata varsa mesajı, yoksa null verir
    public static string? ValidateNew(string? password, string? repeat)
    {
        if ((password ?? "").Length < MinLength) return $"Şifre en az {MinLength} karakter olmalı.";
        if (password != repeat) return "İki şifre aynı değil.";
        return null;
    }
}
