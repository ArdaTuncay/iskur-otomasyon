namespace IskurOtomasyon.Rules;

// Filtreli raporların listesi (gereksinim §7). Ay sonu dökümü ve ödeme listesi T.C. ve IBAN içerdiği için yalnız Fakülte Yönetimi'nde.
public static class ReportCatalog
{
    public const string MonthEnd = "month-end";
    public const string Payment = "payment";   // kullanıcı isteği (23 Ekim; T.C. 19 Kasım'da geri geldi): T.C., ad, telefon, IBAN, saat ve ödenecek tutar

    private static readonly (string Key, string Title)[] All =
    {
        ("student-monthly", "Öğrenci bazında aylık çalışma"),
        ("department-monthly", "Bölüm bazında aylık çalışma"),
        ("faculty-monthly", "Fakülte geneli aylık çalışma"),
        ("student-yearly", "Öğrenci bazında yıllık çalışma"),
        ("planned-actual", "Planlanan ve gerçekleşen günler"),
        ("total-hours", "Toplam çalışma saati"),
        ("leave-absence", "İzin ve devamsızlık"),
        ("advisor-tasks", "Sorumlu personel bazında öğrenci ve görev"),
        ("active-passive", "Aktif ve pasif öğrenciler"),
        ("leave-near", "İzin hakkı sınırına yaklaşanlar"),
        ("dismissal", "İlişik kesme değerlendirmesi gerekenler"),
        (MonthEnd, "Ay sonu dökümü"),
        (Payment, "Ödeme listesi")
    };

    // T.C. ve IBAN içeren raporlar: ekranda maskeli, CSV'de tam; indirme işlem kaydına yazılır
    public static bool HasPersonalData(string key)
    {
        return key == MonthEnd || key == Payment;
    }

    public static List<(string Key, string Title)> For(bool isStaff)
    {
        return All.Where(r => isStaff || !HasPersonalData(r.Key)).ToList();
    }

    // Bilinmeyen ya da yetkisiz anahtar listedeki ilk rapora döner
    public static (string Key, string Title) Find(string? key, bool isStaff)
    {
        var reports = For(isStaff);
        foreach (var report in reports)
        {
            if (report.Key == key) return report;
        }
        return reports[0];
    }
}
