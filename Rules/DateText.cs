namespace IskurOtomasyon.Rules;

// Tarihleri ekranda yazılacak Türkçe metne çeviren küçük yardımcılar (Gün Seçimi ve Onaylar kullanır).
// Ay ve gün adları, Program.cs'teki tr-TR ayarından gelir.
public static class DateText
{
    // Bir tarih ya da tarih aralığı: "13 Ekim", "19 – 23 Ekim", "28 Eylül – 2 Ekim"
    public static string Range(DateOnly start, DateOnly end)
    {
        if (start == end) return start.ToString("d MMMM");
        if (start.Month == end.Month) return $"{start.Day} – {end.Day} {end:MMMM}";
        return $"{start:d MMMM} – {end:d MMMM}";
    }

    // Pazartesi–Cuma haftası: "19 – 23 Ekim haftası"
    public static string WeekTitle(DateOnly monday)
    {
        return Range(monday, monday.AddDays(4)) + " haftası";
    }
}
