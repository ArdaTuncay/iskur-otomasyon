using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Devamsızlık kuralı. Devamsızlık tabloda tutulmaz, her seferinde bu kuralla hesaplanır.
// Devamsız gün: bugünden önceki onaylı çalışma günü; o gün giriş kaydı yok, tatil/muafiyet değil
// ve o günü kapsayan onaylı bir izin ya da mazeret yok.
public static class AbsenceRules
{
    public static int CountAbsences(
        List<WorkDaySelection> approvedSelections, List<Attendance> attendances,
        List<Holiday> holidays, List<AbsenceRequest> approvedRequests, DateOnly today)
    {
        var count = 0;
        foreach (var selection in approvedSelections)
        {
            var day = selection.WorkDate;
            if (day >= today) continue;
            if (attendances.Any(a => a.WorkDate == day)) continue;
            if (WorkDayRules.FindHoliday(day, holidays) != null) continue;
            if (approvedRequests.Any(r => r.StartDate <= day && day <= r.EndDate)) continue;
            count++;
        }
        return count;
    }
}
