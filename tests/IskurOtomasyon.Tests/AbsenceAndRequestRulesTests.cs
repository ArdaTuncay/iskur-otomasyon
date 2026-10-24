using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Devamsızlık hesabı ve uyarısı (AbsenceRules), izin / mazeret / rapor talebi ve izin hakkı (RequestRules, LeaveRules), devam düzeltmesi (CorrectionRules).
public class AbsenceAndRequestRulesTests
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
    public void Leave_must_start_today_or_later()
    {
        Assert.Null(RequestRules.Validate(RequestType.Leave, Today, Today.AddDays(2), "Aile", null, new(), Today));
        Assert.Equal("İzin başlangıcı bugün veya sonrası olmalı.",
            RequestRules.Validate(RequestType.Leave, Today.AddDays(-1), Today, "Aile", null, new(), Today));
    }

    [Fact]
    public void Excuse_is_today_or_last_seven_days()
    {
        Assert.Null(RequestRules.Validate(RequestType.Excuse, Today.AddDays(-7), null, "Hastalık", null, new(), Today));
        Assert.NotNull(RequestRules.Validate(RequestType.Excuse, Today.AddDays(-8), null, "Hastalık", null, new(), Today));
        Assert.NotNull(RequestRules.Validate(RequestType.Excuse, Today.AddDays(1), null, "Hastalık", null, new(), Today));
    }

    [Fact]
    public void Reason_is_required_description_is_optional()
    {
        Assert.Equal("Gerekçe zorunludur.", RequestRules.Validate(RequestType.Leave, Today, Today, "  ", "açıklama", new(), Today));
        Assert.Null(RequestRules.Validate(RequestType.Leave, Today, Today, "Aile", null, new(), Today));
    }

    [Fact]
    public void Health_report_is_a_range_up_to_seven_days_back()
    {
        Assert.Null(RequestRules.Validate(RequestType.HealthReport, Today.AddDays(-7), Today.AddDays(2), "Grip", null, new(), Today));
        Assert.NotNull(RequestRules.Validate(RequestType.HealthReport, Today.AddDays(-8), Today, "Grip", null, new(), Today));
        Assert.NotNull(RequestRules.Validate(RequestType.HealthReport, Today, null, "Grip", null, new(), Today));
    }

    [Fact]
    public void Duration_counts_planned_days_with_half_days_and_skips_holidays()
    {
        var days = new List<PlanDay>
        {
            new() { WorkDate = new(2026, 10, 27), Shift = WorkShift.Full },
            new() { WorkDate = new(2026, 10, 28), Shift = WorkShift.Morning },
            new() { WorkDate = new(2026, 10, 29), Shift = WorkShift.Full },     // Cumhuriyet Bayramı
            new() { WorkDate = new(2026, 11, 2), Shift = WorkShift.Full }       // aralık dışında
        };
        var holidays = new List<Holiday> { new() { StartDate = new(2026, 10, 29), EndDate = new(2026, 10, 29) } };
        Assert.Equal(1.5m, LeaveRules.Duration(new(2026, 10, 26), new(2026, 10, 30), days, holidays));
    }

    [Fact]
    public void Summary_keeps_health_report_out_of_the_allowance()
    {
        var requests = new List<AbsenceRequest>
        {
            new() { Type = RequestType.Leave, Status = ApprovalStatus.Approved, DurationDays = 6 },
            new() { Type = RequestType.Excuse, Status = ApprovalStatus.Approved, DurationDays = 2.5m },
            new() { Type = RequestType.Leave, Status = ApprovalStatus.Pending, DurationDays = 1 },
            new() { Type = RequestType.Leave, Status = ApprovalStatus.Rejected, DurationDays = 3 },
            new() { Type = RequestType.HealthReport, Status = ApprovalStatus.Approved, DurationDays = 4 }
        };
        var summary = LeaveRules.Summarize(requests, WorkDayRulesTests.DefaultRules());
        Assert.Equal((8.5m, 1m, 1.5m, 4m), (summary.Used, summary.Pending, summary.Remaining, summary.HealthReport));
        Assert.True(summary.IsNear);        // kalan 1,5 ≤ 2
        Assert.False(summary.IsExceeded);
    }

    [Fact]
    public void Request_status_has_label_and_chip_colour()
    {
        Assert.Equal(("Bekliyor", "chip--warning"), LeaveRules.StatusChip(ApprovalStatus.Pending));
        Assert.Equal(("Onaylandı", "chip--success"), LeaveRules.StatusChip(ApprovalStatus.Approved));
        Assert.Equal(("Reddedildi", "chip--error"), LeaveRules.StatusChip(ApprovalStatus.Rejected));
    }

    [Fact]
    public void Overlapping_active_request_is_rejected_but_rejected_one_is_ignored()
    {
        var existing = new AbsenceRequest { StartDate = Today.AddDays(1), EndDate = Today.AddDays(3), Status = ApprovalStatus.Pending };
        Assert.Equal("Bu tarihlerde zaten bir talebin var.",
            RequestRules.Validate(RequestType.Leave, Today.AddDays(3), Today.AddDays(4), "Aile", null, new() { existing }, Today));

        existing.Status = ApprovalStatus.Rejected;
        Assert.Null(RequestRules.Validate(RequestType.Leave, Today.AddDays(3), Today.AddDays(4), "Aile", null, new() { existing }, Today));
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
