using System.Security.Cryptography;

namespace IskurOtomasyon.Rules;

// Personel yeni öğrenci eklediğinde verilen rastgele geçici şifre. Karışabilecek karakterler (0/O, 1/l/I) yok:
// personel öğrenciye okuyarak ya da yazarak iletir, öğrenci girişten sonra Profil > Şifre değiştir ile değiştirir.
public static class TemporaryPassword
{
    public const int Length = 10;
    private const string Characters = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    // RandomNumberGenerator: tahmin edilemeyen (kriptografik) rastgele sayı üretir
    public static string Create()
    {
        return RandomNumberGenerator.GetString(Characters, Length);
    }
}
