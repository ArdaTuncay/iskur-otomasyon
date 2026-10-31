using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Aylık plan kuralları (PlanRules): vardiya saatleri, dersle çakışma, plan girme dönemi, haftalık sınır
// (yarım gün 0,5), ay başı/sonu yarım haftalar ve sınav haftası.
public class PlanRulesTests
{
    private static readonly WorkDayRules Rules = WorkDayRulesTests.DefaultRules();

    [Fact]
    public void Shift_hours_and_weights()
    {
        Assert.Equal(7m, PlanRules.Hours(WorkShift.Full, Rules));
        Assert.Equal(3.5m, PlanRules.Hours(WorkShift.Morning, Rules));
        Assert.Equal(3.5m, PlanRules.Hours(WorkShift.Afternoon, Rules));
        Assert.Equal(0.5m, PlanRules.Weight(WorkShift.Afternoon));
    }

    [Fact]
    public void Late_check_in_uses_shift_start_plus_tolerance()
    {
        Assert.False(PlanRules.IsLate(WorkShift.Full, new TimeOnly(9, 15), Rules));
        Assert.True(PlanRules.IsLate(WorkShift.Full, new TimeOnly(9, 16), Rules));
        Assert.False(PlanRules.IsLate(WorkShift.Afternoon, new TimeOnly(12, 45), Rules));   // 12:30 + 15 dk
        Assert.True(PlanRules.IsLate(WorkShift.Afternoon, new TimeOnly(12, 46), Rules));
    }

    [Fact]
    public void Afternoon_lesson_blocks_full_and_afternoon_but_not_morning()
    {
        var lessons = new List<Lesson> { new() { StartTime = new TimeOnly(13, 0), EndTime = new TimeOnly(15, 0) } };
        Assert.True(PlanRules.HasLessonConflict(WorkShift.Full, lessons, Rules));
        Assert.True(PlanRules.HasLessonConflict(WorkShift.Afternoon, lessons, Rules));
        Assert.False(PlanRules.HasLessonConflict(WorkShift.Morning, lessons, Rules));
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
    public void Valid_plan_with_half_days_passes()
    {
        var days = November(choices: new()
        {
            [2] = WorkShift.Full, [9] = WorkShift.Morning, [10] = WorkShift.Afternoon,
            [16] = WorkShift.Full, [23] = WorkShift.Full
        });
        Assert.Null(PlanRules.Validate(days, null, new(), Rules));
    }

    [Fact]
    public void Week_without_a_day_fails_but_half_days_add_up()
    {
        var days = November(choices: new() { [2] = WorkShift.Full, [16] = WorkShift.Full, [23] = WorkShift.Full });
        Assert.Equal("9 – 13 Kasım haftası: haftada en az 1 gün çalışılmalı.", PlanRules.Validate(days, null, new(), Rules));

        var onlyHalf = November(choices: new() { [2] = WorkShift.Full, [9] = WorkShift.Morning, [16] = WorkShift.Full, [23] = WorkShift.Full });
        Assert.Equal("9 – 13 Kasım haftası: haftada en az 1 gün çalışılmalı.", PlanRules.Validate(onlyHalf, null, new(), Rules));
    }

    [Fact]
    public void More_than_three_days_in_a_week_fails()
    {
        var days = November(choices: new()
        {
            [2] = WorkShift.Full, [3] = WorkShift.Full, [4] = WorkShift.Full, [5] = WorkShift.Morning,
            [9] = WorkShift.Full, [16] = WorkShift.Full, [23] = WorkShift.Full
        });
        Assert.Equal("2 – 6 Kasım haftası: haftada en fazla 3 gün çalışılabilir.", PlanRules.Validate(days, null, new(), Rules));
    }

    [Fact]
    public void Last_partial_week_needs_no_minimum_but_counts_previous_month_days_for_maximum()
    {
        // 30 Kasım Pazartesi: hafta Aralık'a taşar, en az gün aranmaz; ama aynı haftada Aralık planında 3 gün varsa aşar
        var days = November(choices: new() { [2] = WorkShift.Full, [9] = WorkShift.Full, [16] = WorkShift.Full, [23] = WorkShift.Full, [30] = WorkShift.Full });
        Assert.Null(PlanRules.Validate(days, null, new(), Rules));
        var december = new Dictionary<DateOnly, decimal> { [new(2026, 12, 1)] = 1, [new(2026, 12, 2)] = 1, [new(2026, 12, 3)] = 1 };
        Assert.Equal("30 Kasım – 4 Aralık haftası: haftada en fazla 3 gün çalışılabilir.", PlanRules.Validate(days, null, december, Rules));
    }

    [Fact]
    public void Exam_week_needs_no_minimum()
    {
        var days = November(choices: new() { [2] = WorkShift.Full, [16] = WorkShift.Full, [23] = WorkShift.Full }, examDays: new[] { 11 });
        Assert.Null(PlanRules.Validate(days, null, new(), Rules));
    }

    [Fact]
    public void Lesson_day_needs_a_note_and_holiday_cannot_be_chosen()
    {
        var days = November(choices: new() { [2] = WorkShift.Full, [9] = WorkShift.Full, [16] = WorkShift.Full, [23] = WorkShift.Full });
        days.Single(d => d.Date.Day == 9).FullConflict = true;
        Assert.Equal("Dersinizin olduğu bir gün seçtiniz; neden seçtiğinizi açıklama alanına yazın.", PlanRules.Validate(days, " ", new(), Rules));
        Assert.Null(PlanRules.Validate(days, "Başka boş günüm yok", new(), Rules));

        days.Single(d => d.Date.Day == 16).Status = PlanDayStatus.Holiday;
        Assert.Equal("16 Kasım Pazartesi: tatil ya da muafiyet günü seçilemez.", PlanRules.Validate(days, "not", new(), Rules));
    }

    // Kasım 2026'nın iş günleri; choices: ayın günü -> vardiya
    internal static List<PlanCalendarDay> November(Dictionary<int, WorkShift> choices, int[]? examDays = null)
    {
        var days = new List<PlanCalendarDay>();
        foreach (var date in PlanRules.WorkDaysOfMonth(2026, 11))
        {
            var day = new PlanCalendarDay { Date = date, Status = PlanDayStatus.Open, IsExamDay = examDays?.Contains(date.Day) == true };
            if (choices.TryGetValue(date.Day, out var shift)) day.Shift = shift;
            days.Add(day);
        }
        return days;
    }
}
