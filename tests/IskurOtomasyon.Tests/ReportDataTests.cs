using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace IskurOtomasyon.Tests;

// Rapor doğruluğu: örnek veride (kurulum günü Salı 20 Ekim 2026; 20 öğrenci) Elif'in Ekim planı 4 gün (16, 19, 20, 21 Ekim;
// haftalık en fazla 3), girişi olan 2 gün (7'şer saat).
// Raporlar bu sayıları ve filtreleri doğru uygulamalı; ay sonu dökümü ve ödeme listesi ekranda maskeli, CSV'de tam.
// LocalDB'de geçici veritabanı.
[Trait("Category", "Veritabani")]
public class ReportDataTests : IDisposable
{
    private readonly AppDbContext _db = TestDatabase.Create();

    public ReportDataTests()
    {
        IConfiguration config = TestDatabase.Config(new() { ["StaffPassword"] = "Deneme12345", ["SamplePassword"] = "Ornek12345" });
        SetupSeeder.Run(_db, config, NullLogger.Instance);
        SampleStudentsSeeder.Run(_db, config, NullLogger.Instance, new DateOnly(2026, 10, 20));
    }

    public void Dispose()
    {
        TestDatabase.Drop(_db);
    }

    [Fact]
    public async Task Monthly_numbers_come_from_approved_plan_days_and_attendance()
    {
        var data = await ReportData.LoadAsync(_db, _db.Students, new ReportFilter { Year = 2026, Month = 10 });
        var elif = data.Students.Single(s => s.User.LoginNo == "101");
        var stats = data.Stats(elif.Id);

        Assert.Equal((4, 2, 14m), (stats.Planned, stats.Actual, stats.Hours));
        Assert.Equal(0, data.Stats(data.Students.Single(s => s.User.LoginNo == "102").Id).Planned);   // Mert'in planı Kasım'da ve bekliyor
    }

    [Fact]
    public async Task Filters_narrow_the_students()
    {
        var byName = await ReportData.LoadAsync(_db, _db.Students, new ReportFilter { Year = 2026, Month = 10, Student = "Elif" });
        var passive = await ReportData.LoadAsync(_db, _db.Students, new ReportFilter { Year = 2026, Status = 2 });
        Assert.Single(byName.Students);
        Assert.Empty(passive.Students);
    }

    [Fact]
    public async Task Month_end_masks_personal_data_on_screen_only()
    {
        var data = await ReportData.LoadAsync(_db, _db.Students, new ReportFilter { Year = 2026, Month = 10, Student = "Elif" });
        var screen = WorkReports.MonthEnd(data, fullPersonalData: false).Rows.Single();
        var csv = WorkReports.MonthEnd(data, fullPersonalData: true).Rows.Single();

        Assert.StartsWith("*******", screen[0]);
        Assert.Equal(data.Students.Single().NationalId, csv[0]);
        Assert.Equal(new[] { "10/2026", "4", "2", "14" }, csv[5..9]);
    }

    // Ödeme listesi: 6 sütun, ekranda T.C. ve IBAN maskeli, CSV'de tam, tutar = gerçekleşen gün × günlük ücret (varsayılan 1375 TL; 2 gün,
    // 14 saat = 2750 TL); Ekim'de gerçekleşen günü olmayan öğrenci (Mert, Zeynep, planı olmayan 107 ve 114) listede yok
    [Fact]
    public async Task Payment_list_is_worked_days_times_wage_for_students_who_worked()
    {
        var data = await ReportData.LoadAsync(_db, _db.Students, new ReportFilter { Year = 2026, Month = 10 });
        var screen = WorkReports.Payment(data, fullPersonalData: false);
        var csv = WorkReports.Payment(data, fullPersonalData: true);
        var elif = data.Students.Single(s => s.User.LoginNo == "101");

        Assert.Equal(new[] { "T.C. kimlik no", "Ad soyad", "Telefon", "IBAN", "Çalışma saati", "Ödenecek tutar (TL)" }, screen.Columns);
        Assert.All(screen.Rows, row => Assert.StartsWith("*******", row[0]));
        Assert.All(screen.Rows, row => Assert.StartsWith("TR**", row[3]));
        Assert.Equal(new[] { elif.NationalId, elif.User.FullName, elif.User.Phone, elif.Iban, "14", 2750m.ToString("N2") }, csv.Rows.Single(r => r[1] == elif.User.FullName));
        Assert.DoesNotContain(csv.Rows, r => r[1] is "Mert Yıldız" or "Zeynep Aydın" or "Fatma Arslan" or "Oğuzhan Kurt");
    }
}
