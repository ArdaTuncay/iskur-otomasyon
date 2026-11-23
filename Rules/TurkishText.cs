using System.Globalization;

namespace IskurOtomasyon.Rules;

// Türkçe metin yardımcıları: sayılara ve isimlere ek getirir ("6'dan 8'e", "Elif Kaya'nın"; ek, okunuşun son hecesine
// göre değişir) ve listeleri Türkçe alfabe sırasıyla sıralar (Ç, Ğ, İ, Ö, Ş, Ü doğru yerde).
public static class TurkishText
{
    // Birim, öğrenci ve kullanıcı listelerinde ada göre sıralama için
    public static readonly StringComparer Comparer = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: false);

    // Son basamağın okunuşuna göre ekler: 1 bir, 2 iki, 3 üç, 4 dört, 5 beş, 6 altı, 7 yedi, 8 sekiz, 9 dokuz
    private static readonly string[] FromSuffix = { "", "den", "den", "ten", "ten", "ten", "dan", "den", "den", "dan" };
    private static readonly string[] ToSuffix = { "", "e", "ye", "e", "e", "e", "ya", "ye", "e", "a" };

    // Sıfırla biten sayılarda onluğun okunuşu belirler: 10 on, 20 yirmi, 30 otuz, 40 kırk, 50 elli, 60 altmış, 70 yetmiş, 80 seksen, 90 doksan
    private static readonly string[] TensFromSuffix = { "", "dan", "den", "dan", "tan", "den", "tan", "ten", "den", "dan" };
    private static readonly string[] TensToSuffix = { "", "a", "ye", "a", "a", "ye", "a", "e", "e", "a" };

    // "6'dan 8'e" (1–99 arası sayılar için; kontenjan 1–30, izin hakkı ve devamsızlık sınırı 1–60)
    public static string FromTo(int from, int to)
    {
        return $"{from}'{Ablative(from)} {to}'{Dative(to)}";
    }

    private static string Ablative(int number)
    {
        return number % 10 == 0 ? TensFromSuffix[number / 10] : FromSuffix[number % 10];
    }

    private static string Dative(int number)
    {
        return number % 10 == 0 ? TensToSuffix[number / 10] : ToSuffix[number % 10];
    }

    // İsme iyelik eki: "Elif Kaya'nın", "Mert Yıldız'ın", "Can Öztürk'ün" (işlem kayıtlarında kullanılır)
    public static string Genitive(string name)
    {
        var lower = name.ToLower(new System.Globalization.CultureInfo("tr-TR"));
        var lastVowel = lower.LastOrDefault(c => "aeıioöuü".Contains(c));
        var suffix = lastVowel switch
        {
            'a' or 'ı' => "ın",
            'o' or 'u' => "un",
            'ö' or 'ü' => "ün",
            _ => "in"
        };
        var endsWithVowel = "aeıioöuü".Contains(lower[^1]);
        return $"{name}'{(endsWithVowel ? "n" : "")}{suffix}";
    }
}
