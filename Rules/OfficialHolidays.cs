namespace IskurOtomasyon.Rules;

// Türkiye'nin her yıl aynı tarihe düşen resmî tatilleri. Kurulumda aktif dönemin içine düşenler tatil olarak eklenir.
// Ramazan ve Kurban bayramı her yıl değiştiği için burada yok; Fakülte Yönetimi onları Ayarlar'dan ekler.
// 28 Ekim öğleden sonrası (arife) da yarım gün olduğu için eklenmez (tatil kaydı tam gündür).
public static class OfficialHolidays
{
    private static readonly (int Month, int Day, string Name)[] Fixed =
    {
        (1, 1, "Yılbaşı"),
        (4, 23, "Ulusal Egemenlik ve Çocuk Bayramı"),
        (5, 1, "Emek ve Dayanışma Günü"),
        (5, 19, "Atatürk'ü Anma, Gençlik ve Spor Bayramı"),
        (7, 15, "Demokrasi ve Milli Birlik Günü"),
        (8, 30, "Zafer Bayramı"),
        (10, 29, "Cumhuriyet Bayramı")
    };

    // start–end arasına (ikisi dahil) düşen sabit tatiller, tarih sırasıyla
    public static List<(DateOnly Date, string Name)> Between(DateOnly start, DateOnly end)
    {
        var result = new List<(DateOnly Date, string Name)>();
        for (var year = start.Year; year <= end.Year; year++)
        {
            foreach (var holiday in Fixed)
            {
                var date = new DateOnly(year, holiday.Month, holiday.Day);
                if (date >= start && date <= end) result.Add((date, holiday.Name));
            }
        }
        return result.OrderBy(h => h.Date).ToList();
    }
}
