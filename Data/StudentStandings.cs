using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrencilerin güncel (en son) katılım dönemindeki devamsızlığı ve izin hakkı. Genel Bakış'taki Uyarılar kartı,
// Öğrenciler listesindeki durum çipi ve detay paneli kullanır. Hesap AbsenceRules ve LeaveRules'ta.
public static class StudentStandings
{
    public static async Task<Dictionary<int, StudentStanding>> LoadAsync(AppDbContext db, List<int> studentIds, WorkDayRules rules)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var periods = await db.ProgramPeriods.Where(p => studentIds.Contains(p.StudentId)).ToListAsync();
        var holidays = await db.Holidays.ToListAsync();
        var pastDays = await PlanDayQueries.Approved(db).Include(d => d.MonthlyPlan).Include(d => d.Attendance)
            .Where(d => studentIds.Contains(d.MonthlyPlan.StudentId) && d.WorkDate < today)
            .ToListAsync();
        var requests = await db.AbsenceRequests.Where(r => studentIds.Contains(r.StudentId)).ToListAsync();
        await LeaveData.RefreshPendingAsync(db, requests);   // "onay bekleyen" güncel plandan

        var result = new Dictionary<int, StudentStanding>();
        foreach (var id in studentIds)
        {
            // Katılım dönemi yoksa (eski kayıt) bütün geçmiş sayılır
            var period = periods.Where(p => p.StudentId == id).OrderByDescending(p => p.StartDate).FirstOrDefault();
            var from = period?.StartDate ?? DateOnly.MinValue;
            var to = period?.EndDate ?? DateOnly.MaxValue;

            var days = pastDays.Where(d => d.MonthlyPlan.StudentId == id && d.WorkDate >= from && d.WorkDate <= to).ToList();
            var periodRequests = requests.Where(r => r.StudentId == id && r.StartDate >= from && r.StartDate <= to).ToList();
            var approved = requests.Where(r => r.StudentId == id && r.Status == ApprovalStatus.Approved).ToList();

            var absences = AbsenceRules.CountAbsences(days, holidays, approved, today);
            result[id] = AbsenceRules.Standing(absences, LeaveRules.Summarize(periodRequests, rules), rules);
        }
        return result;
    }
}
