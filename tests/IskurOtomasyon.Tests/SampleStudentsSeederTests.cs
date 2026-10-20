using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace IskurOtomasyon.Tests;

// Örnek öğrencilerin kurulum gününe göre eklenmesi, tekrar çalışınca çiftlenmemesi ve gün uyarıları.
// LocalDB'de geçici veritabanı kullanır (bkz. TestDatabase).
[Trait("Category", "Veritabani")]
public class SampleStudentsSeederTests : IDisposable
{
    private static readonly DateOnly Tuesday = new(2026, 10, 20);
    private readonly AppDbContext _db = TestDatabase.Create();
    private readonly IConfiguration _config = TestDatabase.Config(new()
    {
        ["StaffPassword"] = "Deneme12345",
        ["SamplePassword"] = "Ornek12345"
    });

    public SampleStudentsSeederTests()
    {
        SetupSeeder.Run(_db, _config, NullLogger.Instance);
    }

    public void Dispose()
    {
        TestDatabase.Drop(_db);
    }

    [Fact]
    public void Adds_three_students_once_with_dates_relative_to_setup_day()
    {
        var warnings = SampleStudentsSeeder.Run(_db, _config, NullLogger.Instance, Tuesday);
        SampleStudentsSeeder.Run(_db, _config, NullLogger.Instance, Tuesday);   // ikinci kez: değişiklik yok

        Assert.Empty(warnings);
        Assert.Equal(3, _db.Students.Count());
        Assert.Equal(3, _db.ProgramPeriods.Count(p => p.EndDate == null));   // üçü de aktif: açık katılım dönemi var
        // Elif ve Mert kayıt formunu doldurmuş, Zeynep'inki eksik (ilk giriş demosu)
        Assert.Equal(new[] { "101", "102" }, _db.Students.Where(s => s.RegisteredAt != null).Select(s => s.User.LoginNo).OrderBy(n => n).ToArray());
        // Elif: bugün onaylı (QR), önceki iki iş günü (Pazartesi ve geçen Cuma) giriş-çıkışlı
        Assert.True(_db.WorkDaySelections.Any(s => s.WorkDate == Tuesday && s.Status == ApprovalStatus.Approved));
        Assert.Equal(new[] { new DateOnly(2026, 10, 16), new DateOnly(2026, 10, 19) },
            _db.Attendances.OrderBy(a => a.WorkDate).Select(a => a.WorkDate).ToArray());
        // Mert: gelecek haftanın Salı ve Perşembe'si bekliyor; Zeynep: gelecek Pazartesi'den izin talebi
        Assert.Equal(new[] { new DateOnly(2026, 10, 27), new DateOnly(2026, 10, 29) },
            _db.WorkDaySelections.Where(s => s.Status == ApprovalStatus.Pending).OrderBy(s => s.WorkDate).Select(s => s.WorkDate).ToArray());
        Assert.Equal(new DateOnly(2026, 10, 26), _db.AbsenceRequests.Single().StartDate);
    }

    [Fact]
    public void Weekend_setup_day_gives_a_warning()
    {
        var warnings = SampleStudentsSeeder.Run(_db, _config, NullLogger.Instance, new DateOnly(2026, 10, 24));   // Cumartesi
        Assert.Contains(warnings, w => w.Contains("hafta sonu"));
    }

    [Fact]
    public void Holiday_setup_day_gives_a_warning()
    {
        var term = _db.Terms.Single();
        _db.Holidays.Add(new Holiday { TermId = term.Id, Name = "Cumhuriyet Bayramı", StartDate = new(2026, 10, 29), EndDate = new(2026, 10, 29) });
        _db.SaveChanges();

        var warnings = SampleStudentsSeeder.Run(_db, _config, NullLogger.Instance, new DateOnly(2026, 10, 29));   // Perşembe, tatil
        Assert.Contains(warnings, w => w.Contains("tatil (Cumhuriyet Bayramı)"));
    }

    [Fact]
    public void Short_sample_password_adds_nothing()
    {
        var config = TestDatabase.Config(new() { ["StaffPassword"] = "Deneme12345", ["SamplePassword"] = "abc" });
        var warnings = SampleStudentsSeeder.Run(_db, config, NullLogger.Instance, Tuesday);

        Assert.Single(warnings);
        Assert.Equal(0, _db.Students.Count());
    }
}
