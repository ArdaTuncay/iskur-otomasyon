namespace IskurOtomasyon.Rules;

// Türkçe ek getiren küçük yardımcı: sayılara "6'dan 8'e", isimlere "Elif Kaya'nın".
// Ek, okunuşun son hecesine göre değişir.
public static class TurkishText
{
    // Son basamağın okunuşuna göre ekler: 1 bir, 2 iki, 3 üç, 4 dört, 5 beş, 6 altı, 7 yedi, 8 sekiz, 9 dokuz
    private static readonly string[] FromSuffix = { "", "den", "den", "ten", "ten", "ten", "dan", "den", "den", "dan" };
    private static readonly string[] ToSuffix = { "", "e", "ye", "e", "e", "e", "ya", "ye", "e", "a" };

    // Sıfırla biten sayılarda onluğun okunuşu belirler: 10 on, 20 yirmi, 30 otuz
    private static readonly string[] TensFromSuffix = { "", "dan", "den", "dan" };
    private static readonly string[] TensToSuffix = { "", "a", "ye", "a" };

    // "6'dan 8'e" (1–39 arası sayılar için; kontenjan 1–30)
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
