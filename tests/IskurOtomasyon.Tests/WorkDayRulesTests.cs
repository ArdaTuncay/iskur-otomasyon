using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// WorkDayRules: ders çakışması, geç giriş, haftanın Pazartesi'si, gün durumu, kontenjan ve seçim doğrulaması.
public class WorkDayRulesTests
{
    // Varsayılan ayarlar: haftada 1–3 gün, 09:00–16:00, 15 dk tolerans
    internal static WorkDayRules DefaultRules()
    {
        var values = new Dictionary<string, string>
        {
            [SettingKeys.MinDaysPerWeek] = "1",
            [SettingKeys.MaxDaysPerWeek] = "3",
            [SettingKeys.WorkStart] = "09:00",
            [SettingKeys.WorkEnd] = "16:00",
            [SettingKeys.HalfDaySplit] = "12:30",
            [SettingKeys.PlanOpenDay] = "15",
            [SettingKeys.PlanCloseDay] = "25",
            [SettingKeys.QrRefreshSeconds] = "30",
            [SettingKeys.LateToleranceMinutes] = "15",
            [SettingKeys.EmailNotifications] = "true",
            [SettingKeys.WorkDayReminders] = "true"
        };
        return new WorkDayRules(values.Select(v => new Setting { Key = v.Key, Value = v.Value }).ToList());
    }

    private static Lesson NewLesson(string start, string end) =>
        new() { DayOfWeek = DayOfWeek.Monday, StartTime = TimeOnly.Parse(start), EndTime = TimeOnly.Parse(end) };

    [Theory]
    [InlineData("10:00", "12:00", true)]    // tamamen içinde
    [InlineData("08:00", "09:01", true)]    // bir dakika bile kesişirse yoğun
    [InlineData("16:00", "18:00", false)]   // çalışma bitince başlıyor
    [InlineData("07:00", "09:00", false)]   // çalışma başlamadan bitiyor
    public void HasLessonConflict_checks_overlap_with_work_hours(string start, string end, bool expected)
    {
        Assert.Equal(expected, DefaultRules().HasLessonConflict(new[] { NewLesson(start, end) }));
    }

    [Fact]
    public void IsLate_uses_tolerance_after_work_start()
    {
        var rules = DefaultRules();
        Assert.False(rules.IsLate(new TimeOnly(9, 15)));
        Assert.True(rules.IsLate(new TimeOnly(9, 16)));
    }

    [Fact]
    public void HoursPerDay_is_work_end_minus_start()
    {
        Assert.Equal(7, DefaultRules().HoursPerDay);
    }

    [Theory]
    [InlineData("2026-10-13", "2026-10-12")]   // Salı -> Pazartesi
    [InlineData("2026-10-12", "2026-10-12")]   // Pazartesi kendisi
    [InlineData("2026-10-18", "2026-10-12")]   // Pazar -> önceki Pazartesi
    public void StartOfWeek_returns_monday(string date, string monday)
    {
        Assert.Equal(DateOnly.Parse(monday), WorkDayRules.StartOfWeek(DateOnly.Parse(date)));
    }

    // 2026–2027 Güz: 21 Eylül 2026 – 31 Ocak 2027
    private static readonly Term FallTerm = new() { StartDate = new(2026, 9, 21), EndDate = new(2027, 1, 31), IsActive = true };

    [Fact]
    public void GetDayStatus_approved_comes_before_holiday()
    {
        var date = new DateOnly(2026, 10, 29);
        var holidays = new List<Holiday> { new() { StartDate = date, EndDate = date, Kind = HolidayKind.OfficialHoliday } };
        var approved = new WorkDaySelection { WorkDate = date, Status = ApprovalStatus.Approved };

        Assert.Equal(SelectionDayStatus.Approved, DefaultRules().GetDayStatus(date, FallTerm, new(), holidays, approved, 0, 5));
        Assert.Equal(SelectionDayStatus.OfficialHoliday, DefaultRules().GetDayStatus(date, FallTerm, new(), holidays, null, 0, 5));
    }

    [Fact]
    public void GetDayStatus_full_quota_keeps_own_pending_selection()
    {
        var date = new DateOnly(2026, 10, 20);
        var pending = new WorkDaySelection { WorkDate = date, Status = ApprovalStatus.Pending };

        Assert.Equal(SelectionDayStatus.QuotaFull, DefaultRules().GetDayStatus(date, FallTerm, new(), new(), null, 3, 3));
        Assert.Equal(SelectionDayStatus.Open, DefaultRules().GetDayStatus(date, FallTerm, new(), new(), pending, 3, 3));
    }

    [Theory]
    [InlineData("2027-02-01", SelectionDayStatus.OutOfTerm)]   // dönem bittikten sonra
    [InlineData("2026-09-18", SelectionDayStatus.OutOfTerm)]   // dönem başlamadan önce
    [InlineData("2027-01-29", SelectionDayStatus.Open)]        // dönemin son haftası
    public void GetDayStatus_locks_days_outside_the_term(string date, SelectionDayStatus expected)
    {
        Assert.Equal(expected, DefaultRules().GetDayStatus(DateOnly.Parse(date), FallTerm, new(), new(), null, 0, 5));
    }

    [Fact]
    public void ValidateSelection_rejects_out_of_term_day()
    {
        // Gün adı uygulamadaki gibi Türkçe yazılsın (uygulamada her istek tr-TR ile çalışır)
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");
        var monday = new DateOnly(2027, 2, 1);
        var days = new List<SelectionDay> { new() { Date = monday, Status = SelectionDayStatus.OutOfTerm } };
        Assert.Equal("Pazartesi: dönem dışında olduğu için seçilemez.", DefaultRules().ValidateSelection(new() { monday }, days, monday));
    }

    [Fact]
    public void CountQuotaUsed_ignores_rejected_selections()
    {
        var date = new DateOnly(2026, 10, 20);
        var selections = new List<WorkDaySelection>
        {
            new() { UnitId = 1, WorkDate = date, Status = ApprovalStatus.Pending },
            new() { UnitId = 1, WorkDate = date, Status = ApprovalStatus.Approved },
            new() { UnitId = 1, WorkDate = date, Status = ApprovalStatus.Rejected },
            new() { UnitId = 2, WorkDate = date, Status = ApprovalStatus.Approved }
        };
        Assert.Equal(2, DefaultRules().CountQuotaUsed(selections, 1, date));
    }

    [Fact]
    public void ValidateSelection_enforces_day_limits_and_past_dates()
    {
        var monday = new DateOnly(2026, 10, 19);
        var days = Enumerable.Range(0, 5).Select(i => new SelectionDay { Date = monday.AddDays(i) }).ToList();
        var rules = DefaultRules();

        Assert.Null(rules.ValidateSelection(new() { monday }, days, monday));
        Assert.Equal("En az 1, en fazla 3 gün seçilebilir.", rules.ValidateSelection(new(), days, monday));
        Assert.NotNull(rules.ValidateSelection(days.Take(4).Select(d => d.Date).ToList(), days, monday));
        Assert.Equal("Geçmiş bir tarih seçilemez.", rules.ValidateSelection(new() { monday }, days, monday.AddDays(1)));
    }
}
