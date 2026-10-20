using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Devamsızlık kuralı. Devamsızlık tabloda tutulmaz, her seferinde bu kuralla hesaplanır.
// Devamsız gün: onaylı planın bugünden önceki günü; o gün giriş kaydı yok, tatil/muafiyet değil, o günü kapsayan onaylı
// bir izin ya da mazeret yok. Plan ay ortasında onaylandıysa onaydan önceki günler devamsızlık sayılmaz.
// approvedDays'in MonthlyPlan ve Attendance bilgileri yüklenmiş olmalı.
public static class AbsenceRules
{
    public static int CountAbsences(List<PlanDay> approvedDays, List<Holiday> holidays, List<AbsenceRequest> approvedRequests, DateOnly today)
    {
        var count = 0;
        foreach (var planDay in approvedDays)
        {
            var day = planDay.WorkDate;
            if (day >= today) continue;
            if (planDay.Attendance != null) continue;
            if (planDay.MonthlyPlan.DecidedAt != null && day < DateOnly.FromDateTime(planDay.MonthlyPlan.DecidedAt.Value.ToLocalTime())) continue;
            if (WorkDayRules.FindHoliday(day, holidays) != null) continue;
            if (approvedRequests.Any(r => r.StartDate <= day && day <= r.EndDate)) continue;
            count++;
        }
        return count;
    }
}
