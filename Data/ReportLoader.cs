using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Raporlar sayfasının hesapları. Mevcut kurallar yeniden kullanılır: çalışılan saat (AttendanceHistory),
// devamsızlık (AbsenceRules), kontenjan doluluğu (WorkDayRules.CountQuotaUsed).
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
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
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

        // Aralıktaki kayıtlar (bugüne kadar)
        var attendances = await _db.Attendances
            .Where(a => a.WorkDate >= from && a.WorkDate <= to).ToListAsync();
        var approved = await _db.WorkDaySelections
            .Where(s => s.Status == ApprovalStatus.Approved && s.WorkDate >= from && s.WorkDate <= to).ToListAsync();
        var holidays = await _db.Holidays.ToListAsync();
        var approvedRequests = await _db.AbsenceRequests.Where(r => r.Status == ApprovalStatus.Approved).ToListAsync();
        var students = await _db.Students.Include(s => s.User).OrderBy(s => s.User.FullName).ToListAsync();

        foreach (var student in students)
        {
            var hours = await AttendanceHistory.GetWorkedHoursAsync(_db, student.Id, rules.HoursPerDay, from, to);
            var own = attendances.Where(a => a.StudentId == student.Id).ToList();
            var absences = AbsenceRules.CountAbsences(
                approved.Where(s => s.StudentId == student.Id).ToList(), own, holidays,
                approvedRequests.Where(r => r.StudentId == student.Id).ToList(), today);

            var lateCount = own.Count(a => a.IsLate);
            var workedDays = own.Count(a => a.CheckOutAt != null);   // tamamlanmış (çıkışı yapılmış) gün
            model.TotalHours += hours;
            model.AbsenceCount += absences;
            model.LateCount += lateCount;
            if (workedDays > 0) model.WorkingStudents++;

            // Puantajda sadece aralıkta kaydı (giriş ya da onaylı gün) olan öğrenciler yer alır
            var hasRecord = own.Count > 0 || approved.Any(s => s.StudentId == student.Id);
            if (!hasRecord) continue;
            model.Rows.Add(new ReportRow
            {
                Name = student.User.FullName,
                WorkedDays = workedDays,
                Hours = hours,
                LateCount = lateCount,
                Absences = absences
            });
        }

        await AddWeekOccupancyAsync(model, rules, today);
        await AddTopUnitsAsync(model);
        return model;
    }

    // Bu haftanın Pzt–Cum günleri: her gün tüm birimlerin dolu kontenjanı toplanır
    private async Task AddWeekOccupancyAsync(StaffReportsViewModel model, WorkDayRules rules, DateOnly today)
    {
        var monday = WorkDayRules.StartOfWeek(today);
        var friday = monday.AddDays(4);
        var units = await _db.Units.ToListAsync();
        var selections = await _db.WorkDaySelections
            .Where(s => s.WorkDate >= monday && s.WorkDate <= friday).ToListAsync();

        model.QuotaTotal = units.Sum(u => u.DailyQuota);
        for (var i = 0; i < 5; i++)
        {
            var date = monday.AddDays(i);
            var used = 0;
            foreach (var unit in units)
            {
                used += rules.CountQuotaUsed(selections, unit.Id, date);
            }
            model.Week.Add(new OccupancyDay { DayName = date.ToString("ddd"), Used = used });
        }
    }

    // Öğrenci sayısı en çok olan 5 birim; eşitlikte ada göre
    private async Task AddTopUnitsAsync(StaffReportsViewModel model)
    {
        var units = await _db.Units
            .Select(u => new TopUnit { Name = u.Name, StudentCount = _db.Students.Count(s => s.UnitId == u.Id) })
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
