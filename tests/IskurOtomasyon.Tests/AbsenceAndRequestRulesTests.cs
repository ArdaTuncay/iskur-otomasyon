using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Devamsızlık hesabı (AbsenceRules) ve izin / mazeret talebi kuralları (RequestRules).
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

        Assert.Equal(1, count);   // sadece -5. gün; bugün henüz devamsızlık sayılmaz
    }

    [Fact]
    public void Days_before_mid_month_approval_are_not_absences()
    {
        // Plan 10 Ekim'de onaylandı: 8 Ekim sayılmaz, 12 Ekim sayılır
        var decided = new DateTime(2026, 10, 10, 9, 0, 0, DateTimeKind.Utc);
        var days = new List<PlanDay> { Approved(new DateOnly(2026, 10, 8), decided), Approved(new DateOnly(2026, 10, 12), decided) };
        Assert.Equal(1, AbsenceRules.CountAbsences(days, new(), new(), Today));
    }

    [Fact]
    public void Leave_must_start_today_or_later()
    {
        Assert.Null(RequestRules.Validate(RequestType.Leave, Today, Today.AddDays(2), "Aile", new(), Today));
        Assert.Equal("İzin başlangıcı bugün veya sonrası olmalı.",
            RequestRules.Validate(RequestType.Leave, Today.AddDays(-1), Today, "Aile", new(), Today));
    }

    [Fact]
    public void Excuse_is_today_or_last_seven_days()
    {
        Assert.Null(RequestRules.Validate(RequestType.Excuse, Today.AddDays(-7), null, "Hastalık", new(), Today));
        Assert.NotNull(RequestRules.Validate(RequestType.Excuse, Today.AddDays(-8), null, "Hastalık", new(), Today));
        Assert.NotNull(RequestRules.Validate(RequestType.Excuse, Today.AddDays(1), null, "Hastalık", new(), Today));
    }

    [Fact]
    public void Description_is_required()
    {
        Assert.Equal("Açıklama zorunludur.", RequestRules.Validate(RequestType.Leave, Today, Today, "  ", new(), Today));
    }

    [Fact]
    public void Overlapping_active_request_is_rejected_but_rejected_one_is_ignored()
    {
        var existing = new AbsenceRequest { StartDate = Today.AddDays(1), EndDate = Today.AddDays(3), Status = ApprovalStatus.Pending };
        Assert.Equal("Bu tarihlerde zaten bir talebin var.",
            RequestRules.Validate(RequestType.Leave, Today.AddDays(3), Today.AddDays(4), "Aile", new() { existing }, Today));

        existing.Status = ApprovalStatus.Rejected;
        Assert.Null(RequestRules.Validate(RequestType.Leave, Today.AddDays(3), Today.AddDays(4), "Aile", new() { existing }, Today));
    }
}
