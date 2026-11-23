using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Data;

// Çalışma raporları (gereksinim §7): öğrenci/bölüm/fakülte bazında aylık, öğrenci bazında yıllık, planlanan–gerçekleşen,
// toplam saat, ay sonu dökümü ve ödeme listesi. Hepsi ReportData'daki aynı sayılardan (StudentStats) üretilir.
public static class WorkReports
{
    public static ReportTable StudentMonthly(ReportData data)
    {
        var table = new ReportTable { Columns = new[] { "Öğrenci", "No", "Bölüm", "Birim", "Planlanan gün", "Gerçekleşen gün", "Saat", "Geç giriş", "Devamsızlık", "İzinli gün" } };
        foreach (var s in data.Students)
        {
            var st = data.Stats(s.Id);
            table.Rows.Add(new[] { s.User.FullName, s.User.LoginNo, s.Department.Name, data.Unit(s.Id), N(st.Planned), N(st.Actual), N(st.Hours), st.Late.ToString(), N(st.Absences), N(st.LeaveDays) });
        }
        return table;
    }

    public static ReportTable DepartmentMonthly(ReportData data)
    {
        var table = new ReportTable { Columns = new[] { "Bölüm", "Öğrenci", "Planlanan gün", "Gerçekleşen gün", "Saat", "Devamsızlık" } };
        foreach (var group in data.Students.GroupBy(s => s.Department.Name).OrderBy(g => g.Key, TurkishText.Comparer))
        {
            var stats = group.Select(s => data.Stats(s.Id)).ToList();
            table.Rows.Add(new[] { group.Key, group.Count().ToString(), N(stats.Sum(x => x.Planned)), N(stats.Sum(x => x.Actual)), N(stats.Sum(x => x.Hours)), N(stats.Sum(x => x.Absences)) });
        }
        return table;
    }

    // Satır başına bir ay (ay seçildiyse yalnız o ay)
    public static ReportTable FacultyMonthly(ReportData data)
    {
        var table = new ReportTable { Columns = new[] { "Ay", "Çalışan öğrenci", "Planlanan gün", "Gerçekleşen gün", "Saat", "Devamsızlık" } };
        var months = data.Filter.Month == null ? Enumerable.Range(1, 12) : new[] { data.Filter.Month.Value };
        foreach (var month in months)
        {
            var stats = data.Students.Select(s => data.Stats(s.Id, month)).ToList();
            if (stats.All(x => x.Planned == 0)) continue;   // planı olmayan ay yazılmaz
            var title = new DateOnly(data.Filter.Year, month, 1).ToString("MMMM yyyy");
            table.Rows.Add(new[] { title, stats.Count(x => x.Actual > 0).ToString(), N(stats.Sum(x => x.Planned)), N(stats.Sum(x => x.Actual)), N(stats.Sum(x => x.Hours)), N(stats.Sum(x => x.Absences)) });
        }
        return table;
    }

    // Yıllık: ay filtresi yok sayılır (controller bütün yılı yükler)
    public static ReportTable StudentYearly(ReportData data)
    {
        var table = new ReportTable { Columns = new[] { "Öğrenci", "Bölüm", "Planlanan gün", "Gerçekleşen gün", "Toplam saat", "Devamsızlık" } };
        foreach (var s in data.Students)
        {
            var st = data.Stats(s.Id);
            table.Rows.Add(new[] { s.User.FullName, s.Department.Name, N(st.Planned), N(st.Actual), N(st.Hours), N(st.Absences) });
        }
        table.Note = $"{data.Filter.Year} yılının tamamı.";
        return table;
    }

    public static ReportTable PlannedActual(ReportData data)
    {
        var table = new ReportTable { Columns = new[] { "Öğrenci", "Bölüm", "Planlanan gün", "Gerçekleşen gün", "Fark", "Gerçekleşme" } };
        foreach (var s in data.Students)
        {
            var st = data.Stats(s.Id);
            var rate = st.Planned == 0 ? "—" : $"%{Math.Round(st.Actual * 100 / st.Planned)}";
            table.Rows.Add(new[] { s.User.FullName, s.Department.Name, N(st.Planned), N(st.Actual), N(st.Actual - st.Planned), rate });
        }
        return table;
    }

    public static ReportTable TotalHours(ReportData data)
    {
        var table = new ReportTable { Columns = new[] { "Öğrenci", "Bölüm", "Sorumlu personel", "Toplam saat" } };
        var rows = data.Students.Select(s => (Student: s, Hours: data.Stats(s.Id).Hours)).OrderByDescending(x => x.Hours).ToList();
        foreach (var row in rows)
        {
            table.Rows.Add(new[] { row.Student.User.FullName, row.Student.Department.Name, data.Advisor(row.Student.Id), N(row.Hours) });
        }
        table.Rows.Add(new[] { "Toplam", "", "", N(rows.Sum(x => x.Hours)) });
        return table;
    }

    // Ay sonu dökümü (yalnız Fakülte Yönetimi). Ekranda T.C. ve IBAN maskeli, CSV'de tam (dışa aktarma işlem kaydına yazılır).
    public static ReportTable MonthEnd(ReportData data, bool fullPersonalData)
    {
        var table = new ReportTable { Columns = new[] { "T.C. kimlik no", "Ad soyad", "IBAN", "Bölüm", "Birim", "Ay/Yıl", "Planlanan gün", "Gerçekleşen gün", "Toplam saat", "İzinli gün" } };
        var period = data.Filter.Month == null ? data.Filter.Year.ToString() : $"{data.Filter.Month:00}/{data.Filter.Year}";
        foreach (var s in data.Students)
        {
            var st = data.Stats(s.Id);
            var (nationalId, iban) = PersonalData(s, fullPersonalData);
            table.Rows.Add(new[] { nationalId, s.User.FullName, iban, s.Department.Name, data.Unit(s.Id), period, N(st.Planned), N(st.Actual), N(st.Hours), N(st.LeaveDays) });
        }
        table.Note = MaskNote;
        return table;
    }

    // Ödeme listesi (yalnız Fakülte Yönetimi; kullanıcı isteği, 23 Ekim, 4 Kasım, 19 Kasım): T.C., ad soyad, telefon, IBAN, çalışma
    // saati ve tutar; T.C. 19 Kasım'da geri geldi, ekranda maskeli, CSV/Excel'de tam. Ücret tam gün (7 saat) için Ayarlar'dan (1375 TL); tutar saate göre orantılı: yarım gün 687,50 TL.
    // Saati olmayan öğrenciye ödeme çıkmaz, listeye girmez.
    public static ReportTable Payment(ReportData data, bool fullPersonalData)
    {
        var table = new ReportTable { Columns = new[] { "T.C. kimlik no", "Ad soyad", "Telefon", "IBAN", "Çalışma saati", "Ödenecek tutar (TL)" } };
        var dailyWage = data.Rules.DailyWage;
        var fullDayHours = PlanRules.Hours(WorkShift.Full, data.Rules);   // 09:00–16:00 = 7 saat
        var totalHours = 0m;
        var totalAmount = 0m;
        foreach (var s in data.Students)
        {
            var hours = data.Stats(s.Id).Hours;
            if (hours == 0) continue;
            var amount = Math.Round(hours * dailyWage / fullDayHours, 2);
            var (nationalId, iban) = PersonalData(s, fullPersonalData);
            table.Rows.Add(new[] { nationalId, s.User.FullName, s.User.Phone ?? "", iban, N(hours), Money(amount) });
            totalHours += hours;
            totalAmount += amount;
        }
        table.Note = $"Tutar = çalışma saati ÷ {N(fullDayHours)} × günlük ücret ({Money(dailyWage)} TL, Ayarlar'dan); yarım gün {Money(dailyWage / 2m)} TL. "
            + $"Toplam {N(totalHours)} saat, {Money(totalAmount)} TL. Ekranda T.C. ve IBAN maskelidir; tam hâli CSV ve Excel dosyasındadır, dışa aktarma işlem kaydına yazılır.";
        return table;
    }

    private const string MaskNote = "Ekranda T.C. ve IBAN maskelidir; tam hâli CSV'dedir ve dışa aktarma işlem kaydına yazılır.";

    // Ekranda maskeli, CSV'de tam T.C. ve IBAN (kayıt formu doldurulmadıysa CSV'de boş)
    private static (string NationalId, string Iban) PersonalData(Student s, bool full)
    {
        if (full) return (s.NationalId ?? "", s.Iban ?? "");
        return (PersonalDataRules.MaskNationalId(s.NationalId), PersonalDataRules.MaskIban(s.Iban));
    }

    public static string N(decimal value) => value.ToString("0.#");

    // Para: iki ondalık ve binlik ayraç ("1.400,00"); Türkçe Excel sayı olarak okur
    private static string Money(decimal value) => value.ToString("N2");
}
