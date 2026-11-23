using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// İŞKUR boyunca en fazla 140 iş günü (ProgramDayRules, 19 Kasım): geçmiş gün girişi varsa, bugünkü ve ileri gün izinli
// değilse sayılır; yarım gün 0,5. Plan sınırı aşamaz.
public class ProgramDayRulesTests
{
    private static readonly DateOnly Today = new(2026, 11, 23);

    private static PlanDay Day(DateOnly date, WorkShift shift = WorkShift.Full, bool attended = false)
    {
        return new PlanDay { WorkDate = date, Shift = shift, Attendance = attended ? new Attendance() : null };
    }

    [Fact]
    public void Worked_past_days_and_coming_days_count_but_absences_and_leaves_do_not()
    {
        var days = new List<PlanDay>
        {
            Day(Today.AddDays(-7), attended: true),                       // gerçekleşen: 1
            Day(Today.AddDays(-6), WorkShift.Morning, attended: true),    // gerçekleşen yarım: 0,5
            Day(Today.AddDays(-5)),                                       // gelinmedi: 0
            Day(Today),                                                   // bugün: 1
            Day(Today.AddDays(2)),                                        // izinli: 0
            Day(Today.AddDays(3), WorkShift.Afternoon)                    // planlı yarım: 0,5
        };
        Assert.Equal(3m, ProgramDayRules.Count(days, new() { Today.AddDays(2) }, Today));
    }

    [Fact]
    public void Plan_cannot_go_over_140_days()
    {
        Assert.Null(ProgramDayRules.Check(128, 12, 140));       // tam 140
        Assert.Equal("İŞKUR boyunca en fazla 140 gün çalışılabilir: kalan 12 gün, bu plan 12,5 gün.", ProgramDayRules.Check(128, 12.5m, 140));
        Assert.Equal("İŞKUR boyunca en fazla 140 gün çalışılabilir: kalan 0 gün, bu plan 1 gün.", ProgramDayRules.Check(141, 1, 140));
        Assert.Null(ProgramDayRules.Check(141, 1, 150));    // sınır Ayarlar'dan: 150 yapılınca geçer
    }
}
