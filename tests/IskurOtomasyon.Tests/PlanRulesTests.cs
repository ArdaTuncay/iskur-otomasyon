using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Aylık plan kuralları (PlanRules): günlük saat, geç giriş, plan girme dönemi, haftalık sınır, ay başı/sonu yarım
// haftalar ve sınav haftası. Her gün tam gündür (yarım gün 23 Kasım'da kalktı).
public class PlanRulesTests
{
    private static readonly WorkDayRules Rules = WorkDayRulesTests.DefaultRules();

    [Fact]
    public void Work_day_is_seven_hours()
    {
        Assert.Equal(7m, PlanRules.Hours(Rules));   // 09:00–16:00
    }

    [Fact]
    public void Late_check_in_uses_work_start_plus_tolerance()
    {
        Assert.False(PlanRules.IsLate(new TimeOnly(9, 15), Rules));
        Assert.True(PlanRules.IsLate(new TimeOnly(9, 16), Rules));
    }

    [Fact]
    public void Afternoon_lesson_conflicts_with_the_work_day()
    {
        var lessons = new List<Lesson> { new() { StartTime = new TimeOnly(13, 0), EndTime = new TimeOnly(15, 0) } };
        Assert.True(Rules.HasLessonConflict(lessons));
    }

    [Fact]
    public void Window_is_open_between_15th_and_25th()
    {
        Assert.False(PlanRules.IsWindowOpen(new DateOnly(2026, 10, 14), Rules));
        Assert.True(PlanRules.IsWindowOpen(new DateOnly(2026, 10, 15), Rules));
        Assert.True(PlanRules.IsWindowOpen(new DateOnly(2026, 10, 25), Rules));
        Assert.False(PlanRules.IsWindowOpen(new DateOnly(2026, 10, 26), Rules));
    }

    [Fact]
    public void Rejected_plan_can_be_corrected_outside_the_window()
    {
        var day31 = new DateOnly(2026, 10, 31);   // plan girme dönemi (15–25) kapalı
        Assert.True(PlanRules.CanEdit(ApprovalStatus.Rejected, isNextMonth: true, day31, Rules));
        Assert.False(PlanRules.CanEdit(ApprovalStatus.Pending, isNextMonth: true, day31, Rules));
        Assert.False(PlanRules.CanEdit(null, isNextMonth: true, day31, Rules));
        Assert.True(PlanRules.CanEdit(ApprovalStatus.Rejected, isNextMonth: false, day31, Rules));
        Assert.False(PlanRules.CanEdit(ApprovalStatus.Approved, isNextMonth: false, day31, Rules));
    }

    [Fact]
    public void November_2026_has_21_work_days()
    {
        var days = PlanRules.WorkDaysOfMonth(2026, 11);
        Assert.Equal(21, days.Count);
        Assert.Equal(new DateOnly(2026, 11, 2), days[0]);   // 1 Kasım Pazar
    }

    [Fact]
    public void Valid_plan_passes()
    {
        var days = November(chosen: new[] { 2, 9, 10, 16, 23 });
        Assert.Null(PlanRules.Validate(days, null, new(), Rules));
    }

    [Fact]
    public void Week_without_a_day_fails()
    {
        var days = November(chosen: new[] { 2, 16, 23 });
        Assert.Equal("9 – 13 Kasım haftası: haftada en az 1 gün çalışılmalı.", PlanRules.Validate(days, null, new(), Rules));
    }

    [Fact]
    public void More_than_three_days_in_a_week_fails()
    {
        var days = November(chosen: new[] { 2, 3, 4, 5, 9, 16, 23 });
        Assert.Equal("2 – 6 Kasım haftası: haftada en fazla 3 gün çalışılabilir.", PlanRules.Validate(days, null, new(), Rules));
    }

    [Fact]
    public void Last_partial_week_needs_no_minimum_but_counts_previous_month_days_for_maximum()
    {
        // 30 Kasım Pazartesi: hafta Aralık'a taşar, en az gün aranmaz; ama aynı haftada Aralık planında 3 gün varsa aşar
        var days = November(chosen: new[] { 2, 9, 16, 23, 30 });
        Assert.Null(PlanRules.Validate(days, null, new(), Rules));
        var december = new List<DateOnly> { new(2026, 12, 1), new(2026, 12, 2), new(2026, 12, 3) };
        Assert.Equal("30 Kasım – 4 Aralık haftası: haftada en fazla 3 gün çalışılabilir.", PlanRules.Validate(days, null, december, Rules));
    }

    [Fact]
    public void Exam_week_needs_no_minimum()
    {
        var days = November(chosen: new[] { 2, 16, 23 }, examDays: new[] { 11 });
        Assert.Null(PlanRules.Validate(days, null, new(), Rules));
    }

    [Fact]
    public void Lesson_day_needs_a_note_and_holiday_cannot_be_chosen()
    {
        var days = November(chosen: new[] { 2, 9, 16, 23 });
        days.Single(d => d.Date.Day == 9).HasConflict = true;
        Assert.Equal("Dersinizin olduğu bir gün seçtiniz; neden seçtiğinizi açıklama alanına yazın.", PlanRules.Validate(days, " ", new(), Rules));
        Assert.Null(PlanRules.Validate(days, "Başka boş günüm yok", new(), Rules));

        days.Single(d => d.Date.Day == 16).Status = PlanDayStatus.Holiday;
        Assert.Equal("16 Kasım Pazartesi: tatil ya da muafiyet günü seçilemez.", PlanRules.Validate(days, "not", new(), Rules));
    }

    // Kasım 2026'nın iş günleri; chosen: seçilen günler (ayın günü)
    internal static List<PlanCalendarDay> November(int[] chosen, int[]? examDays = null)
    {
        var days = new List<PlanCalendarDay>();
        foreach (var date in PlanRules.WorkDaysOfMonth(2026, 11))
        {
            days.Add(new PlanCalendarDay
            {
                Date = date, Status = PlanDayStatus.Open, IsChosen = chosen.Contains(date.Day), IsExamDay = examDays?.Contains(date.Day) == true
            });
        }
        return days;
    }
}
