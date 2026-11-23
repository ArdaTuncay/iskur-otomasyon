using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Fakülte Yönetimi'nin plan düzenlemesi (gereksinim §2.1, StaffPlanEditController): geçmiş günler değişmez ama haftalık
// sınırda sabit sayılır (PlanRules.Validate'in fixedWeights'i); geçmiş gün kaldıysa ileri günlerin hepsi çıkarılabilir.
public class StaffPlanEditRulesTests
{
    private static readonly WorkDayRules Rules = WorkDayRulesTests.DefaultRules();

    // 11 Kasım'da düzenleniyor: 2–11 Kasım geçmiş (gri, seçilemez), sonrası seçilebilir
    private static List<PlanCalendarDay> EditedOn11th(Dictionary<int, WorkShift> futureChoices)
    {
        var days = PlanRulesTests.November(futureChoices);
        foreach (var day in days.Where(d => d.Date.Day <= 11)) day.Status = PlanDayStatus.Past;
        return days;
    }

    [Fact]
    public void Past_days_count_for_the_weekly_maximum()
    {
        // 9 ve 10 Kasım geçmişte tam gün; aynı haftaya 12 ve 13 eklenirse 4 gün olur
        var past = new Dictionary<DateOnly, decimal> { [new(2026, 11, 9)] = 1, [new(2026, 11, 10)] = 1 };
        var days = EditedOn11th(new() { [12] = WorkShift.Full, [13] = WorkShift.Full, [16] = WorkShift.Full, [23] = WorkShift.Full });
        Assert.Equal("9 – 13 Kasım haftası: haftada en fazla 3 gün çalışılabilir.", PlanRules.Validate(days, "neden", past, Rules, allowEmpty: true));
    }

    [Fact]
    public void Past_day_fills_the_weekly_minimum()
    {
        // 9 Kasım geçmişte çalışıldı; haftanın kalan günleri (12, 13) boş kalabilir
        var past = new Dictionary<DateOnly, decimal> { [new(2026, 11, 9)] = 1 };
        var days = EditedOn11th(new() { [16] = WorkShift.Full, [23] = WorkShift.Full });
        Assert.Null(PlanRules.Validate(days, "neden", past, Rules, allowEmpty: true));
    }

    [Fact]
    public void Removing_every_future_day_still_needs_the_weekly_minimum()
    {
        var past = new Dictionary<DateOnly, decimal> { [new(2026, 11, 9)] = 1 };
        var days = EditedOn11th(new());
        Assert.Equal("En az bir çalışma günü seçin: sigorta için her ay en az 1 gün çalışılır.", PlanRules.Validate(days, "neden", past, Rules));
        Assert.Equal("16 – 20 Kasım haftası: haftada en az 1 gün çalışılmalı.", PlanRules.Validate(days, "neden", past, Rules, allowEmpty: true));
    }
}
