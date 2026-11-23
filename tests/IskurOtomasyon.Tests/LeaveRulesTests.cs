using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// İzin kuralları (LeaveRules, 19 Kasım toplantısı): izin onaylı plandaki bir gün için, bugün ve sonrası; onay yok, hemen
// haktan düşer (tam gün 1, yarım gün 0,5); gün gelmeden geri alınabilir, geri alınan izin düşmez. Varsayılan hak 10 gün.
public class LeaveRulesTests
{
    private static readonly DateOnly Today = new(2026, 10, 13);   // Salı

    private static PlanDay Day(DateOnly date, WorkShift shift = WorkShift.Full) => new() { WorkDate = date, Shift = shift };

    // Ayın başka bir planlı günü (izinsiz): "ayın son çalışma günü" kuralına takılmasın diye
    private static readonly List<PlanDay> OtherDays = new() { Day(Today.AddDays(7)) };

    private static LeaveSummary Summary(decimal used = 0)
    {
        var leaves = used == 0 ? new List<Leave>() : new List<Leave> { new() { Date = Today.AddDays(-7), Days = used } };
        return LeaveRules.Summarize(leaves, 10, WorkDayRulesTests.DefaultRules());
    }

    [Fact]
    public void Leave_is_taken_for_an_approved_plan_day_today_or_later()
    {
        Assert.Null(LeaveRules.CanTake(Day(Today), OtherDays, new(), new(), Summary(), Today));
        Assert.Null(LeaveRules.CanTake(Day(Today.AddDays(2)), OtherDays, new(), new(), Summary(), Today));
        Assert.Equal("Geçmiş bir gün için izin alınamaz.", LeaveRules.CanTake(Day(Today.AddDays(-1)), OtherDays, new(), new(), Summary(), Today));
        Assert.Equal("İzin yalnız onaylı planınızdaki bir çalışma günü için alınabilir.", LeaveRules.CanTake(null, OtherDays, new(), new(), Summary(), Today));
    }

    [Fact]
    public void Same_day_holiday_and_attended_day_are_rejected()
    {
        var date = Today.AddDays(1);
        var taken = new List<Leave> { new() { Date = date, Days = 1 } };
        Assert.Equal("Bu gün için zaten izin aldınız.", LeaveRules.CanTake(Day(date), OtherDays, new(), taken, Summary(), Today));

        var holiday = new List<Holiday> { new() { StartDate = date, EndDate = date } };
        Assert.Equal("Bu gün tatil; izin almanıza gerek yok.", LeaveRules.CanTake(Day(date), OtherDays, holiday, new(), Summary(), Today));

        var attended = Day(Today);
        attended.Attendance = new Attendance();
        Assert.Equal("Giriş yaptığınız gün için izin alınamaz.", LeaveRules.CanTake(attended, OtherDays, new(), new(), Summary(), Today));
    }

    [Fact]
    public void Remaining_allowance_must_cover_the_day()
    {
        Assert.NotNull(LeaveRules.CanTake(Day(Today), OtherDays, new(), new(), Summary(used: 9.5m), Today));                       // tam gün, kalan 0,5
        Assert.Null(LeaveRules.CanTake(Day(Today, WorkShift.Morning), OtherDays, new(), new(), Summary(used: 9.5m), Today));       // yarım gün sığar
    }

    // Sigorta için ayda en az 1 gün (19 Kasım): ayın izinsiz kalan son çalışma günü için izin alınamaz
    [Fact]
    public void Last_working_day_of_the_month_cannot_be_taken()
    {
        var date = Today.AddDays(1);
        var other = Today.AddDays(7);
        const string error = "Ayın son çalışma gününe izin alınamaz: sigorta için her ay en az 1 gün çalışılır.";
        Assert.Equal(error, LeaveRules.CanTake(Day(date), new() { Day(date) }, new(), new(), Summary(), Today));
        Assert.Null(LeaveRules.CanTake(Day(date), new() { Day(date), Day(other) }, new(), new(), Summary(), Today));

        var otherOnLeave = new List<Leave> { new() { Date = other, Days = 1 } };
        Assert.Equal(error, LeaveRules.CanTake(Day(date), new() { Day(date), Day(other) }, new(), otherOnLeave, Summary(), Today));
        var otherHoliday = new List<Holiday> { new() { StartDate = other, EndDate = other } };
        Assert.Equal(error, LeaveRules.CanTake(Day(date), new() { Day(date), Day(other) }, otherHoliday, new(), Summary(), Today));

        // Ayın geçmiş günü: giriş yapıldıysa çalışılmış sayılır, gelinmediyse sayılmaz
        var worked = Day(Today.AddDays(-1));
        worked.Attendance = new Attendance();
        Assert.Null(LeaveRules.CanTake(Day(date), new() { worked, Day(date) }, new(), new(), Summary(), Today));
        Assert.Equal(error, LeaveRules.CanTake(Day(date), new() { Day(Today.AddDays(-1)), Day(date) }, new(), new(), Summary(), Today));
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
        var summary = LeaveRules.Summarize(leaves, 10, WorkDayRulesTests.DefaultRules());
        Assert.Equal((10, 1.5m, 8.5m), (summary.Allowance, summary.Used, summary.Remaining));
        Assert.False(summary.IsNear);
        Assert.False(summary.IsExceeded);
    }

    // 19 Kasım, madde 4: katılım dönemi 4 aydan kısaysa 6, 4 ay ya da daha uzunsa 10 gün; açık dönemin bitişi akademik dönemin sonu
    [Theory]
    [InlineData("2026-09-21", "2027-01-31", 10)]   // güz dönemi boyunca
    [InlineData("2026-09-01", "2026-12-31", 10)]   // tam 4 ay
    [InlineData("2026-09-01", "2026-12-30", 6)]    // 4 aydan bir gün kısa
    [InlineData("2026-11-23", "2027-01-31", 6)]    // geç başlayan (ör. 140 günden azı kalan) öğrenci
    public void Allowance_depends_on_the_participation_period_length(string start, string end, int expected)
    {
        var period = new ProgramPeriod { StartDate = DateOnly.Parse(start), EndDate = DateOnly.Parse(end) };
        Assert.Equal(expected, LeaveRules.Allowance(period, new(), WorkDayRulesTests.DefaultRules()));
    }

    [Fact]
    public void Open_period_ends_with_its_term_and_missing_period_gets_the_long_allowance()
    {
        var rules = WorkDayRulesTests.DefaultRules();
        var terms = new List<Term> { new() { StartDate = new(2026, 9, 21), EndDate = new(2027, 1, 31), IsActive = true } };
        Assert.Equal(10, LeaveRules.Allowance(new ProgramPeriod { StartDate = new(2026, 9, 21) }, terms, rules));
        Assert.Equal(6, LeaveRules.Allowance(new ProgramPeriod { StartDate = new(2026, 12, 1) }, terms, rules));
        Assert.Equal(10, LeaveRules.Allowance(null, terms, rules));
    }

    [Fact]
    public void Plan_status_has_label_and_chip_colour()
    {
        Assert.Equal(("Bekliyor", "chip--warning"), ApprovalChip.For(ApprovalStatus.Pending));
        Assert.Equal(("Onaylandı", "chip--success"), ApprovalChip.For(ApprovalStatus.Approved));
        Assert.Equal(("Reddedildi", "chip--error"), ApprovalChip.For(ApprovalStatus.Rejected));
    }
}
