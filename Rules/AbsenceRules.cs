using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Devamsızlık kuralı. Devamsızlık tabloda tutulmaz, her seferinde bu kuralla hesaplanır.
// Devamsız gün: onaylı planın bugünden önceki günü; o gün giriş kaydı yok, tatil/muafiyet değil, o günü kapsayan onaylı
// bir izin, mazeret ya da sağlık raporu yok. Yarım gün 0,5 sayılır. Plan ay ortasında onaylandıysa onaydan önceki günler
// devamsızlık sayılmaz. approvedDays'in MonthlyPlan ve Attendance bilgileri yüklenmiş olmalı.
public static class AbsenceRules
{
    public static decimal CountAbsences(List<PlanDay> approvedDays, List<Holiday> holidays, List<AbsenceRequest> approvedRequests, DateOnly today)
    {
        decimal count = 0;
        foreach (var planDay in approvedDays)
        {
            var day = planDay.WorkDate;
            if (day >= today) continue;
            if (planDay.Attendance != null) continue;
            if (planDay.MonthlyPlan.DecidedAt != null && day < DateOnly.FromDateTime(planDay.MonthlyPlan.DecidedAt.Value.ToLocalTime())) continue;
            if (WorkDayRules.FindHoliday(day, holidays) != null) continue;
            if (approvedRequests.Any(r => r.StartDate <= day && day <= r.EndDate)) continue;
            count += PlanRules.Weight(planDay.Shift);
        }
        return count;
    }

    // Öğrencinin durumu ve uyarısı. Sistem yalnızca uyarır; ilişik kesme kararını Fakülte Yönetimi verir.
    // Öncelik: devamsızlık sınırı > izin hakkı aşıldı > devamsızlığa yaklaştı > izin hakkı azaldı.
    public static StudentStanding Standing(decimal absences, LeaveSummary leave, WorkDayRules rules)
    {
        var standing = new StudentStanding { Absences = absences, AbsenceLimit = rules.AbsenceLimitDays, Leave = leave };
        if (absences > rules.AbsenceLimitDays) standing.Set("Devamsızlık sınırı aşıldı", "chip--error");
        else if (absences == rules.AbsenceLimitDays) standing.Set("Devamsızlık sınırında", "chip--error");
        else if (leave.IsExceeded) standing.Set("İzin hakkı aşıldı", "chip--error");
        else if (absences >= rules.AbsenceWarningDays) standing.Set("Devamsızlığa yaklaştı", "chip--warning");
        else if (leave.IsNear) standing.Set("İzin hakkı azaldı", "chip--warning");
        return standing;
    }
}

// Öğrencinin güncel katılım dönemindeki devamsızlığı ve izin hakkı; uyarı yoksa Warning boştur
public class StudentStanding
{
    public decimal Absences { get; set; }
    public int AbsenceLimit { get; set; }
    public LeaveSummary Leave { get; set; } = new();
    public string? Warning { get; private set; }
    public string ChipClass { get; private set; } = "";
    public bool IsSevere => ChipClass == "chip--error";

    public void Set(string warning, string chipClass)
    {
        Warning = warning;
        ChipClass = chipClass;
    }
}
