using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Çalışma tablosundaki haftalık düzen metni (PlanPattern).
public class PlanPatternTests
{
    private static PlanDay Day(int day, bool lesson = false) =>
        new() { WorkDate = new DateOnly(2026, 11, day), HasLessonConflict = lesson };

    [Fact]
    public void Weekdays_are_listed_once()
    {
        var days = new List<PlanDay> { Day(3), Day(5), Day(10), Day(12) };
        Assert.Equal("Sal, Per", PlanPattern.Text(days));   // 3 ve 10 Kasım Salı, 5 ve 12 Kasım Perşembe
    }

    [Fact]
    public void Lesson_days_are_counted()
    {
        // 2 Kasım Pazartesi dersli, Salı ve Perşembe
        var days = new List<PlanDay> { Day(2, lesson: true), Day(3), Day(5) };
        Assert.Equal("Pzt, Sal, Per · 1 dersli gün", PlanPattern.Text(days));
    }

    [Fact]
    public void Empty_plan_has_no_text()
    {
        Assert.Equal("", PlanPattern.Text(new List<PlanDay>()));
    }
}
