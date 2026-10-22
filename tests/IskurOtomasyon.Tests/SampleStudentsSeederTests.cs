using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;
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
        // Elif: Ekim'in onaylı planında bugün (Salı), önceki iki iş günü (geçen Cuma ve Pazartesi) giriş-çıkışlı
        var approvedDays = _db.PlanDays.Where(d => d.MonthlyPlan.Status == ApprovalStatus.Approved).Select(d => d.WorkDate).ToList();
        Assert.Contains(Tuesday, approvedDays);
        Assert.Equal(new[] { new DateOnly(2026, 10, 16), new DateOnly(2026, 10, 19) },
            _db.Attendances.OrderBy(a => a.PlanDay.WorkDate).Select(a => a.PlanDay.WorkDate).ToArray());
        Assert.All(_db.Attendances.ToList(), a => Assert.Equal(7m, a.Hours));
        // Mert: Kasım planı bekliyor (her hafta Salı tam gün + Perşembe öğleden sonra, ilk Pazartesi sabahı dersli)
        var mertPlan = _db.MonthlyPlans.Include(p => p.Days).Single(p => p.Status == ApprovalStatus.Pending);
        Assert.Equal((2026, 11), (mertPlan.Year, mertPlan.Month));
        Assert.Equal(new DateOnly(2026, 11, 2), mertPlan.Days.Single(d => d.HasLessonConflict).WorkDate);
        Assert.Null(PlanRules.Validate(November(mertPlan), mertPlan.StudentNote, new(), WorkDayRulesTests.DefaultRules()));   // kurallara uyar
        // Zeynep: gelecek Pazartesi'den izin talebi
        Assert.Equal(new DateOnly(2026, 10, 26), _db.AbsenceRequests.Single().StartDate);
    }

    // Kurulum haftanın hangi günü yapılırsa yapılsın Elif'in planında bugün vardır ve hiçbir haftada 3 günden fazla yoktur
    [Theory]
    [InlineData(19)]   // Pazartesi
    [InlineData(20)]
    [InlineData(21)]
    [InlineData(22)]
    [InlineData(23)]   // Cuma
    public void Sample_plan_keeps_today_and_weekly_limit(int day)
    {
        var today = new DateOnly(2026, 10, day);
        SampleStudentsSeeder.Run(_db, _config, NullLogger.Instance, today);

        var elifDays = _db.PlanDays.Where(d => d.MonthlyPlan.Status == ApprovalStatus.Approved).Select(d => d.WorkDate).ToList();
        Assert.Contains(today, elifDays);
        Assert.All(elifDays.GroupBy(WorkDayRules.StartOfWeek), week => Assert.True(week.Count() <= 3));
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

    // Planın günleri, PlanRules.Validate'in beklediği takvim günlerine çevrilir (Kasım 2026 iş günleri)
    private static List<PlanCalendarDay> November(MonthlyPlan plan)
    {
        return PlanRules.WorkDaysOfMonth(2026, 11).Select(date => new PlanCalendarDay
        {
            Date = date,
            Status = PlanDayStatus.Open,
            Shift = plan.Days.FirstOrDefault(d => d.WorkDate == date)?.Shift,
            MorningConflict = date == new DateOnly(2026, 11, 2)
        }).ToList();
    }
}
