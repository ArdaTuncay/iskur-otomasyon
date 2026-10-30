using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Devamsızlık hesabı ve uyarısı (AbsenceRules), devam düzeltmesi (CorrectionRules).
public class AbsenceRulesTests
{
    private static readonly DateOnly Today = new(2026, 10, 13);

    // Onaylı planın bir günü; plan bir ay önce onaylanmış (onaydan sonraki günler devamsızlık sayılabilir)
    private static PlanDay Approved(DateOnly date, DateTime? decidedAt = null, bool attended = false)
    {
        var plan = new MonthlyPlan { Status = ApprovalStatus.Approved, DecidedAt = decidedAt ?? new DateTime(2026, 9, 1) };
        return new PlanDay { WorkDate = date, MonthlyPlan = plan, Attendance = attended ? new Attendance() : null };
    }

    [Fact]
    public void CountAbsences_counts_only_unexcused_past_days()
    {
        var holiday = Today.AddDays(-4);
        var onLeave = Today.AddDays(-1);
        var days = new List<PlanDay>
        {
            Approved(Today.AddDays(-6), attended: true), Approved(Today.AddDays(-5)), Approved(holiday), Approved(onLeave), Approved(Today)
        };

        var count = AbsenceRules.CountAbsences(
            days,
            new List<Holiday> { new() { StartDate = holiday, EndDate = holiday } },
            new List<AbsenceRequest> { new() { StartDate = onLeave, EndDate = onLeave } },
            Today);

        Assert.Equal(1m, count);   // sadece -5. gün; bugün henüz devamsızlık sayılmaz
    }

    [Fact]
    public void Days_before_mid_month_approval_are_not_absences()
    {
        // Plan 10 Ekim'de onaylandı: 8 Ekim sayılmaz, 12 Ekim sayılır
        var decided = new DateTime(2026, 10, 10, 9, 0, 0, DateTimeKind.Utc);
        var days = new List<PlanDay> { Approved(new DateOnly(2026, 10, 8), decided), Approved(new DateOnly(2026, 10, 12), decided) };
        Assert.Equal(1m, AbsenceRules.CountAbsences(days, new(), new(), Today));
    }

    [Fact]
    public void Half_day_absence_counts_as_half()
    {
        var day = Approved(Today.AddDays(-1));
        day.Shift = WorkShift.Afternoon;
        Assert.Equal(0.5m, AbsenceRules.CountAbsences(new() { day }, new(), new(), Today));
    }

    [Theory]
    [InlineData(3, 5, null)]
    [InlineData(4, 5, "Devamsızlığa yaklaştı")]
    [InlineData(5, 5, "Devamsızlık sınırında")]
    [InlineData(6, 5, "Devamsızlık sınırı aşıldı")]
    [InlineData(0, -1, "İzin hakkı aşıldı")]
    [InlineData(0, 2, "İzin hakkı azaldı")]
    public void Standing_warns_by_priority(int absences, int remainingLeave, string? expected)
    {
        var leave = new LeaveSummary { Remaining = remainingLeave, IsExceeded = remainingLeave < 0, IsNear = remainingLeave >= 0 && remainingLeave <= 2 };
        Assert.Equal(expected, AbsenceRules.Standing(absences, leave, WorkDayRulesTests.DefaultRules()).Warning);
    }

    [Fact]
    public void Correction_needs_reason_check_in_and_later_check_out()
    {
        var nine = new TimeOnly(9, 0);
        Assert.Null(CorrectionRules.Validate(Today, nine, new TimeOnly(16, 0), "QR okutulamadı", Today));
        Assert.Equal("Düzeltme nedeni zorunludur.", CorrectionRules.Validate(Today, nine, null, " ", Today));
        Assert.Equal("Giriş saatini girin.", CorrectionRules.Validate(Today, null, null, "Neden", Today));
        Assert.Equal("Çıkış saati girişten sonra olmalı.", CorrectionRules.Validate(Today, nine, nine, "Neden", Today));
        Assert.Equal("Gelecek bir günün kaydı düzeltilemez.", CorrectionRules.Validate(Today.AddDays(1), nine, null, "Neden", Today));
    }
}
