using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Çalışma tablosundaki haftalık düzen metni (PlanPattern).
public class PlanPatternTests
{
    private static PlanDay Day(int day, WorkShift shift, bool lesson = false) =>
        new() { WorkDate = new DateOnly(2026, 11, day), Shift = shift, HasLessonConflict = lesson };

    [Fact]
    public void Full_days_list_weekdays_once()
    {
        var days = new List<PlanDay> { Day(3, WorkShift.Full), Day(5, WorkShift.Full), Day(10, WorkShift.Full), Day(12, WorkShift.Full) };
        Assert.Equal("Sal, Per · tam gün", PlanPattern.Text(days));   // 3 ve 10 Kasım Salı, 5 ve 12 Kasım Perşembe
    }

    [Fact]
    public void Half_days_and_lesson_days_are_written()
    {
        // 2 Kasım Pazartesi sabahı (dersli), Salı tam gün, Perşembe öğleden sonra
        var days = new List<PlanDay> { Day(2, WorkShift.Morning, lesson: true), Day(3, WorkShift.Full), Day(5, WorkShift.Afternoon) };
        Assert.Equal("Pzt (öö), Sal, Per (ös) · 1 dersli gün", PlanPattern.Text(days));
    }

    [Fact]
    public void Empty_plan_has_no_text()
    {
        Assert.Equal("", PlanPattern.Text(new List<PlanDay>()));
    }
}
