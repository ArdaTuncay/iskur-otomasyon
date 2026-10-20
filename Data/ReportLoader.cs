using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Raporlar sayfasının hesapları. Mevcut kurallar yeniden kullanılır: devamsızlık (AbsenceRules), onaylı ve yer tutan plan
// günleri (PlanDayQueries). Saat, devam kaydına çıkışta yazılan vardiya saatlerinin toplamıdır (yarım gün 3,5).
// Varsayılan aralık bu ayın 1'inden bugüne; Ayarlar'daki arşivden bir dönem verilirse o dönemin tarihleri.
public class ReportLoader
{
    private const int TopUnitCount = 5;
    private readonly AppDbContext _db;

    public ReportLoader(AppDbContext db)
    {
        _db = db;
    }

    public async Task<StaffReportsViewModel> LoadAsync(Term? term = null)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var from = new DateOnly(today.Year, today.Month, 1);
        var to = today;
        var model = new StaffReportsViewModel
        {
            PeriodText = $"{today:MMMM yyyy} · 1 – {today:d MMMM} · Tüm birimler"
        };
        if (term != null)
        {
            from = term.StartDate;
            to = term.EndDate < today ? term.EndDate : today;
            model.TermId = term.Id;
            model.PeriodText = $"{term.Name} · {DateText.Range(term.StartDate, term.EndDate)} {term.EndDate.Year} · Tüm birimler";
        }

        // Aralıktaki onaylı plan günleri (girişleriyle) ve izinler; devamsızlık ve puantaj bunlardan hesaplanır
        var approved = await PlanDayQueries.Approved(_db).Include(d => d.MonthlyPlan).Include(d => d.Attendance)
            .Where(d => d.WorkDate >= from && d.WorkDate <= to).ToListAsync();
        var holidays = await _db.Holidays.ToListAsync();
        var approvedRequests = await _db.AbsenceRequests.Where(r => r.Status == ApprovalStatus.Approved).ToListAsync();
        var students = await _db.Students.Include(s => s.User).ToListAsync();

        foreach (var student in students.OrderBy(s => s.User.FullName, TurkishText.Comparer))
        {
            var own = approved.Where(d => d.MonthlyPlan.StudentId == student.Id).ToList();
            var attended = own.Where(d => d.Attendance != null).Select(d => d.Attendance!).ToList();
            var hours = attended.Where(a => a.CheckOutAt != null).Sum(a => a.Hours ?? 0);
            var absences = AbsenceRules.CountAbsences(own, holidays, approvedRequests.Where(r => r.StudentId == student.Id).ToList(), today);

            var lateCount = attended.Count(a => a.IsLate);
            var workedDays = attended.Count(a => a.CheckOutAt != null);   // tamamlanmış (çıkışı yapılmış) gün
            model.TotalHours += hours;
            model.AbsenceCount += absences;
            model.LateCount += lateCount;
            if (workedDays > 0) model.WorkingStudents++;

            // Puantajda sadece aralıkta onaylı plan günü olan öğrenciler yer alır
            if (own.Count == 0) continue;
            model.Rows.Add(new ReportRow
            {
                Name = student.User.FullName,
                WorkedDays = workedDays,
                Hours = hours,
                LateCount = lateCount,
                Absences = absences
            });
        }

        await AddWeekOccupancyAsync(model, today);
        await AddTopUnitsAsync(model);
        return model;
    }

    // Bu haftanın Pzt–Cum günleri: her gün tüm birimlerde yer tutan (bekleyen + onaylı plan) gün sayısı
    private async Task AddWeekOccupancyAsync(StaffReportsViewModel model, DateOnly today)
    {
        var monday = WorkDayRules.StartOfWeek(today);
        var friday = monday.AddDays(4);
        var dates = await PlanDayQueries.Holding(_db).Where(d => d.WorkDate >= monday && d.WorkDate <= friday)
            .Select(d => d.WorkDate).ToListAsync();

        model.QuotaTotal = await _db.Units.SumAsync(u => u.DailyQuota);
        for (var i = 0; i < 5; i++)
        {
            var date = monday.AddDays(i);
            model.Week.Add(new OccupancyDay { DayName = date.ToString("ddd"), Used = dates.Count(d => d == date) });
        }
    }

    // Öğrenci sayısı en çok olan 5 birim; eşitlikte ada göre
    private async Task AddTopUnitsAsync(StaffReportsViewModel model)
    {
        var units = await _db.Units
            .Select(u => new TopUnit { Name = u.Name, StudentCount = _db.UnitAssignments.Count(a => a.UnitId == u.Id && a.EndDate == null) })
            .Where(u => u.StudentCount > 0)
            .OrderByDescending(u => u.StudentCount).ThenBy(u => u.Name)
            .Take(TopUnitCount)
            .ToListAsync();

        var max = units.Count > 0 ? units[0].StudentCount : 1;
        foreach (var unit in units)
        {
            unit.WidthPercent = unit.StudentCount * 100 / max;
        }
        model.TopUnits = units;
    }
}
