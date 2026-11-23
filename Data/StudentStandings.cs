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
        var leaves = await db.Leaves.Where(l => studentIds.Contains(l.StudentId)).ToListAsync();
        var terms = await db.Terms.ToListAsync();

        var result = new Dictionary<int, StudentStanding>();
        foreach (var id in studentIds)
        {
            // Katılım dönemi yoksa (eski kayıt) bütün geçmiş sayılır
            var period = periods.Where(p => p.StudentId == id).OrderByDescending(p => p.StartDate).FirstOrDefault();
            var from = period?.StartDate ?? DateOnly.MinValue;
            var to = period?.EndDate ?? DateOnly.MaxValue;

            var days = pastDays.Where(d => d.MonthlyPlan.StudentId == id && d.WorkDate >= from && d.WorkDate <= to).ToList();
            var periodLeaves = leaves.Where(l => l.StudentId == id && l.Date >= from && l.Date <= to).ToList();
            var leaveDates = periodLeaves.Where(l => l.CancelledAt == null).Select(l => l.Date).ToList();

            var absences = AbsenceRules.CountAbsences(days, holidays, leaveDates, today);
            var allowance = LeaveRules.Allowance(period, terms, rules);   // dönemin uzunluğuna göre 6 ya da 10 gün
            result[id] = AbsenceRules.Standing(absences, LeaveRules.Summarize(periodLeaves, allowance, rules), rules);
        }
        return result;
    }
}
