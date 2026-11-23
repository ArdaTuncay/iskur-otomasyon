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
            [SettingKeys.LeaveAllowanceDays] = "10",
            [SettingKeys.LeaveAllowanceShortDays] = "6",
            [SettingKeys.LeaveLongPeriodMonths] = "4",
            [SettingKeys.LeaveWarningDays] = "2",
            [SettingKeys.AbsenceLimitDays] = "5",
            [SettingKeys.AbsenceWarningDays] = "4",
            [SettingKeys.ProgramMaxDays] = "140",
            [SettingKeys.DailyWage] = "1375",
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

    [Theory]
    [InlineData("2026-10-13", "2026-10-12")]   // Salı -> Pazartesi
    [InlineData("2026-10-12", "2026-10-12")]   // Pazartesi kendisi
    [InlineData("2026-10-18", "2026-10-12")]   // Pazar -> önceki Pazartesi
    public void StartOfWeek_returns_monday(string date, string monday)
    {
        Assert.Equal(DateOnly.Parse(monday), WorkDayRules.StartOfWeek(DateOnly.Parse(date)));
    }

    // QR penceresi 08:30–16:30, hafta içi ve tatil olmayan günlerde
    [Theory]
    [InlineData("2026-10-20 08:29", false)]
    [InlineData("2026-10-20 08:30", true)]
    [InlineData("2026-10-20 16:30", true)]
    [InlineData("2026-10-20 16:31", false)]
    [InlineData("2026-10-24 10:00", false)]   // Cumartesi
    [InlineData("2026-10-29 10:00", false)]   // Cumhuriyet Bayramı
    public void Qr_is_open_only_in_work_hours_of_work_days(string now, bool expected)
    {
        var holidays = new List<Holiday> { new() { StartDate = new(2026, 10, 29), EndDate = new(2026, 10, 29) } };
        Assert.Equal(expected, DefaultRules().IsQrOpen(DateTime.Parse(now), holidays));
    }

    // Kurulumda eklenen sabit resmî tatiller: güz döneminde 29 Ekim ve 1 Ocak, baharda 23 Nisan, 1 Mayıs, 19 Mayıs
    [Fact]
    public void Fixed_official_holidays_inside_the_term()
    {
        var fall = OfficialHolidays.Between(new DateOnly(2026, 9, 21), new DateOnly(2027, 1, 31));
        Assert.Equal(new[] { new DateOnly(2026, 10, 29), new DateOnly(2027, 1, 1) }, fall.Select(h => h.Date).ToArray());
        Assert.Equal(3, OfficialHolidays.Between(new DateOnly(2027, 2, 15), new DateOnly(2027, 6, 30)).Count);
    }
}
