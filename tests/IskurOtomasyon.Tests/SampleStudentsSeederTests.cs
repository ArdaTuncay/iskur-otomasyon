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
    public void Adds_twenty_registered_students_once_with_dates_relative_to_setup_day()
    {
        var warnings = SampleStudentsSeeder.Run(_db, _config, NullLogger.Instance, Tuesday);
        SampleStudentsSeeder.Run(_db, _config, NullLogger.Instance, Tuesday);   // ikinci kez: değişiklik yok

        Assert.Empty(warnings);
        var students = _db.Students.Include(s => s.User).OrderBy(s => s.User.LoginNo).ToList();
        Assert.Equal(Enumerable.Range(101, 20).Select(n => n.ToString()), students.Select(s => s.User.LoginNo));   // sırayla 101–120
        Assert.Equal(20, _db.ProgramPeriods.Count(p => p.EndDate == null));   // hepsi aktif: açık katılım dönemi var
        // Hepsinin kayıt formu dolu; T.C. ve IBAN kurallardan geçer ve her öğrencide farklı
        Assert.All(students, s => Assert.Null(RegistrationRules.Validate(s.NationalId, s.Iban, s.User.Phone, s.User.Email, s.EnrollmentYear, 2026)));
        Assert.Equal(20, students.Select(s => s.NationalId).Distinct().Count());
        // Elif: Ekim'in onaylı planında bugün (Salı), önceki iki iş günü (geçen Cuma ve Pazartesi) giriş-çıkışlı
        var elifDays = _db.PlanDays.Where(d => d.MonthlyPlan.Student.User.LoginNo == "101").ToList();
        Assert.Contains(Tuesday, elifDays.Select(d => d.WorkDate));
        var elifAttendances = _db.Attendances.Where(a => a.PlanDay.MonthlyPlan.Student.User.LoginNo == "101").OrderBy(a => a.PlanDay.WorkDate).ToList();
        Assert.Equal(new[] { new DateOnly(2026, 10, 16), new DateOnly(2026, 10, 19) }, elifAttendances.Select(a => a.PlanDay.WorkDate));
        Assert.All(elifAttendances, a => Assert.Equal(7m, a.Hours));
        // Mert: Kasım planı bekliyor (her hafta Salı tam gün + Perşembe öğleden sonra, ilk Pazartesi sabahı dersli)
        var mertPlan = _db.MonthlyPlans.Include(p => p.Days).Single(p => p.Student.User.LoginNo == "102");
        Assert.Equal((2026, 11), (mertPlan.Year, mertPlan.Month));
        Assert.Equal(new DateOnly(2026, 11, 2), mertPlan.Days.Single(d => d.HasLessonConflict).WorkDate);
        Assert.Null(PlanRules.Validate(November(mertPlan), mertPlan.StudentNote, new(), WorkDayRulesTests.DefaultRules()));   // kurallara uyar
        // Örnek izin: 104–120'den birinin Ekim'deki ilk gelecek günü; o ay ondan sonra da planlı günü var (ay izinle bitmez)
        var leave = _db.Leaves.Include(l => l.Student.User).Single();
        Assert.True(int.Parse(leave.Student.User.LoginNo) >= 104);
        Assert.True(leave.Date > Tuesday && leave.Date.Month == 10);
        Assert.Contains(_db.PlanDays.Where(d => d.MonthlyPlan.StudentId == leave.StudentId).ToList(), d => d.WorkDate > leave.Date && d.WorkDate.Month == 10);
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

        var elifDays = _db.PlanDays.Where(d => d.MonthlyPlan.Student.User.LoginNo == "101").Select(d => d.WorkDate).ToList();
        Assert.Contains(today, elifDays);
        Assert.All(elifDays.GroupBy(WorkDayRules.StartOfWeek), week => Assert.True(week.Count() <= 3));
    }

    // 104–120'nin planları da kurallara uyar: hafta içi, tatil değil, haftada en fazla 3 gün, birim kontenjanı aşılmaz.
    // Demo durumları: 107 ve 114'ün Ekim planı yok, 110'un Kasım planı gerekçeyle reddedilmiş, 116 son günlerinde toplam
    // 4 gün gelmemiş (yarım gün 0,5; devamsızlık uyarısının eşiği 4).
    [Fact]
    public void Generated_plans_follow_the_rules_and_cover_the_demo_cases()
    {
        SampleStudentsSeeder.Run(_db, _config, NullLogger.Instance, Tuesday);
        var holidays = _db.Holidays.ToList();
        var days = _db.PlanDays.Include(d => d.MonthlyPlan).ThenInclude(p => p.Student).ThenInclude(s => s.User)
            .Include(d => d.Unit).Include(d => d.Attendance).ToList();

        Assert.All(days, d => Assert.True(d.WorkDate.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)));
        Assert.All(days, d => Assert.Null(WorkDayRules.FindHoliday(d.WorkDate, holidays)));
        Assert.All(days.GroupBy(d => (d.MonthlyPlan.StudentId, WorkDayRules.StartOfWeek(d.WorkDate))), week => Assert.True(week.Sum(d => PlanRules.Weight(d.Shift)) <= 3));
        var holding = days.Where(d => d.MonthlyPlan.Status != ApprovalStatus.Rejected);
        Assert.All(holding.GroupBy(d => (d.UnitId, d.WorkDate)), g => Assert.True(g.Count() <= g.First().Unit.DailyQuota));

        var plans = days.Select(d => d.MonthlyPlan).Distinct().ToList();
        Assert.DoesNotContain(plans, p => p.Month == 10 && (p.Student.User.LoginNo == "107" || p.Student.User.LoginNo == "114"));
        Assert.NotNull(plans.Single(p => p.Status == ApprovalStatus.Rejected && p.Student.User.LoginNo == "110").RejectReason);
        // Kurulum gününe göre devamsızlık (AbsenceRules): 116'da 4 gün (uyarı eşiği), 104–120'nin diğerlerinde hiç
        foreach (var group in days.Where(d => d.MonthlyPlan.Status == ApprovalStatus.Approved).GroupBy(d => d.MonthlyPlan.Student.User.LoginNo))
        {
            if (string.Compare(group.Key, "104") < 0) continue;   // 101–103'ün planları SamplePlans'ta
            var expected = group.Key == "116" ? 4m : 0m;
            Assert.Equal(expected, AbsenceRules.CountAbsences(group.ToList(), holidays, new(), Tuesday));
        }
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
