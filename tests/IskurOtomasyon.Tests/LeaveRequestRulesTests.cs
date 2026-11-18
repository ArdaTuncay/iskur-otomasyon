using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// İzin / mazeret / rapor talebi (RequestRules) ve izin hakkı (LeaveRules).
public class LeaveRequestRulesTests
{
    private static readonly DateOnly Today = new(2026, 10, 13);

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
    public void Zero_duration_note_only_for_leave_and_excuse_that_count()
    {
        Assert.NotNull(LeaveRules.ZeroDurationNote(RequestType.Leave, ApprovalStatus.Approved, 0));
        Assert.Contains("yeniden hesaplanır", LeaveRules.ZeroDurationNote(RequestType.Excuse, ApprovalStatus.Pending, 0));
        Assert.Null(LeaveRules.ZeroDurationNote(RequestType.Leave, ApprovalStatus.Approved, 0.5m));
        Assert.Null(LeaveRules.ZeroDurationNote(RequestType.Leave, ApprovalStatus.Rejected, 0));
        Assert.Null(LeaveRules.ZeroDurationNote(RequestType.HealthReport, ApprovalStatus.Approved, 0));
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
}
