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

    [Theory]
    [InlineData("2026-10-13", "2026-10-12")]   // Salı -> Pazartesi
    [InlineData("2026-10-12", "2026-10-12")]   // Pazartesi kendisi
    [InlineData("2026-10-18", "2026-10-12")]   // Pazar -> önceki Pazartesi
    public void StartOfWeek_returns_monday(string date, string monday)
    {
        Assert.Equal(DateOnly.Parse(monday), WorkDayRules.StartOfWeek(DateOnly.Parse(date)));
    }
}
