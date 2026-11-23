using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// İzin kuralları (LeaveRules, 19 Kasım toplantısı): izin onaylı plandaki bir gün için, bugün ve sonrası; onay yok, hemen
// haktan düşer (tam gün 1, yarım gün 0,5); gün gelmeden geri alınabilir, geri alınan izin düşmez. Varsayılan hak 10 gün.
public class LeaveRulesTests
{
    private static readonly DateOnly Today = new(2026, 10, 13);   // Salı

    private static PlanDay Day(DateOnly date, WorkShift shift = WorkShift.Full) => new() { WorkDate = date, Shift = shift };

    private static LeaveSummary Summary(decimal used = 0)
    {
        var leaves = used == 0 ? new List<Leave>() : new List<Leave> { new() { Date = Today.AddDays(-7), Days = used } };
        return LeaveRules.Summarize(leaves, WorkDayRulesTests.DefaultRules());
    }

    [Fact]
    public void Leave_is_taken_for_an_approved_plan_day_today_or_later()
    {
        Assert.Null(LeaveRules.CanTake(Day(Today), new(), new(), Summary(), Today));
        Assert.Null(LeaveRules.CanTake(Day(Today.AddDays(2)), new(), new(), Summary(), Today));
        Assert.Equal("Geçmiş bir gün için izin alınamaz.", LeaveRules.CanTake(Day(Today.AddDays(-1)), new(), new(), Summary(), Today));
        Assert.Equal("İzin yalnız onaylı planınızdaki bir çalışma günü için alınabilir.", LeaveRules.CanTake(null, new(), new(), Summary(), Today));
    }

    [Fact]
    public void Same_day_holiday_and_attended_day_are_rejected()
    {
        var date = Today.AddDays(1);
        var taken = new List<Leave> { new() { Date = date, Days = 1 } };
        Assert.Equal("Bu gün için zaten izin aldınız.", LeaveRules.CanTake(Day(date), new(), taken, Summary(), Today));

        var holiday = new List<Holiday> { new() { StartDate = date, EndDate = date } };
        Assert.Equal("Bu gün tatil; izin almanıza gerek yok.", LeaveRules.CanTake(Day(date), holiday, new(), Summary(), Today));

        var attended = Day(Today);
        attended.Attendance = new Attendance();
        Assert.Equal("Giriş yaptığınız gün için izin alınamaz.", LeaveRules.CanTake(attended, new(), new(), Summary(), Today));
    }

    [Fact]
    public void Remaining_allowance_must_cover_the_day()
    {
        Assert.NotNull(LeaveRules.CanTake(Day(Today), new(), new(), Summary(used: 9.5m), Today));                       // tam gün, kalan 0,5
        Assert.Null(LeaveRules.CanTake(Day(Today, WorkShift.Morning), new(), new(), Summary(used: 9.5m), Today));       // yarım gün sığar
    }

    [Fact]
    public void Leave_can_be_cancelled_only_before_its_day()
    {
        Assert.Null(LeaveRules.CanCancel(new Leave { Date = Today.AddDays(1) }, Today));
        Assert.Equal("Günü gelen izin geri alınamaz.", LeaveRules.CanCancel(new Leave { Date = Today }, Today));
        Assert.NotNull(LeaveRules.CanCancel(new Leave { Date = Today.AddDays(1), CancelledAt = DateTime.UtcNow }, Today));
        Assert.NotNull(LeaveRules.CanCancel(null, Today));
    }

    [Fact]
    public void Cancelled_leave_does_not_count_and_half_day_counts_half()
    {
        var leaves = new List<Leave>
        {
            new() { Date = Today, Days = 1 },
            new() { Date = Today.AddDays(1), Days = 0.5m },
            new() { Date = Today.AddDays(2), Days = 1, CancelledAt = DateTime.UtcNow }
        };
        var summary = LeaveRules.Summarize(leaves, WorkDayRulesTests.DefaultRules());
        Assert.Equal((10, 1.5m, 8.5m), (summary.Allowance, summary.Used, summary.Remaining));
        Assert.False(summary.IsNear);
        Assert.False(summary.IsExceeded);
    }

    [Fact]
    public void Plan_status_has_label_and_chip_colour()
    {
        Assert.Equal(("Bekliyor", "chip--warning"), ApprovalChip.For(ApprovalStatus.Pending));
        Assert.Equal(("Onaylandı", "chip--success"), ApprovalChip.For(ApprovalStatus.Approved));
        Assert.Equal(("Reddedildi", "chip--error"), ApprovalChip.For(ApprovalStatus.Rejected));
    }
}
