using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Filtreli raporların ortak verisi: filtrelere uyan öğrenciler (kapsam StudentScope'tan) ve tarih aralığındaki onaylı plan
// günleri, girişler, tatiller, onaylı talepler. Bir kez okunur; her rapor buradan hesaplar (WorkReports, StatusReports).
public class ReportData
{
    public ReportFilter Filter { get; private set; } = new();
    public List<Student> Students { get; private set; } = new();
    public Dictionary<int, string> Units { get; private set; } = new();
    public Dictionary<int, string> Advisors { get; private set; } = new();   // öğrenci → güncel danışman adı
    public List<PlanDay> Days { get; private set; } = new();
    public List<Holiday> Holidays { get; private set; } = new();
    public List<AbsenceRequest> ApprovedRequests { get; private set; } = new();
    public WorkDayRules Rules { get; private set; } = null!;

    public static async Task<ReportData> LoadAsync(AppDbContext db, IQueryable<Student> visible, ReportFilter filter)
    {
        var students = visible.Include(s => s.User).Include(s => s.Department).AsQueryable();
        if (filter.DepartmentId != null) students = students.Where(s => s.DepartmentId == filter.DepartmentId);
        if (filter.AdvisorId != null)
        {
            students = students.Where(s => db.AdvisorAssignments.Any(a => a.StudentId == s.Id && a.AdvisorUserId == filter.AdvisorId && a.EndDate == null));
        }
        if (!string.IsNullOrWhiteSpace(filter.Student))
        {
            var text = filter.Student.Trim();
            students = students.Where(s => s.User.FullName.Contains(text) || s.User.LoginNo.Contains(text));
        }
        if (filter.Status == 1) students = students.Where(s => db.ProgramPeriods.Any(p => p.StudentId == s.Id && p.EndDate == null));
        if (filter.Status == 2) students = students.Where(s => !db.ProgramPeriods.Any(p => p.StudentId == s.Id && p.EndDate == null));
        // Program başlangıç ve bitiş tarihi (gereksinim §10): katılım dönemi rapor aralığında başlayan ya da biten
        var from = filter.From();
        var to = filter.To();
        if (filter.Status == 3) students = students.Where(s => db.ProgramPeriods.Any(p => p.StudentId == s.Id && p.StartDate >= from && p.StartDate <= to));
        if (filter.Status == 4) students = students.Where(s => db.ProgramPeriods.Any(p => p.StudentId == s.Id && p.EndDate >= from && p.EndDate <= to));

        var data = new ReportData { Filter = filter };
        data.Students = (await students.ToListAsync()).OrderBy(s => s.User.FullName, TurkishText.Comparer).ToList();
        var ids = data.Students.Select(s => s.Id).ToList();
        data.Units = await CurrentUnit.NamesAsync(db);
        data.Advisors = await db.AdvisorAssignments.Include(a => a.AdvisorUser)
            .Where(a => a.EndDate == null && ids.Contains(a.StudentId))
            .ToDictionaryAsync(a => a.StudentId, a => a.AdvisorUser.FullName);
        data.Days = await PlanDayQueries.Approved(db).Include(d => d.MonthlyPlan).Include(d => d.Attendance)
            .Where(d => ids.Contains(d.MonthlyPlan.StudentId) && d.WorkDate >= from && d.WorkDate <= to)
            .ToListAsync();
        data.Holidays = await db.Holidays.ToListAsync();
        data.ApprovedRequests = await db.AbsenceRequests
            .Where(r => ids.Contains(r.StudentId) && r.Status == ApprovalStatus.Approved).ToListAsync();
        data.Rules = new WorkDayRules(await db.Settings.ToListAsync());
        await ReportExtraFilters.ApplyAsync(db, data);   // çalışma günü/saati, devam, izin, uyarı filtreleri
        return data;
    }

    // Ek filtreler öğrenci listesini ve sayılan günleri daraltır; kalan öğrencilerin günleri tutulur
    public void Narrow(List<Student> students, List<PlanDay> days)
    {
        var ids = students.Select(s => s.Id).ToHashSet();
        Students = students;
        Days = days.Where(d => ids.Contains(d.MonthlyPlan.StudentId)).ToList();
    }

    // Öğrencinin aralıktaki sayıları; month verilirse yalnız o ay (fakülte geneli aylık satırları için)
    public StudentStats Stats(int studentId, int? month = null)
    {
        var days = Days.Where(d => d.MonthlyPlan.StudentId == studentId && (month == null || d.WorkDate.Month == month)).ToList();
        var requests = ApprovedRequests.Where(r => r.StudentId == studentId).ToList();
        var stats = new StudentStats { Absences = AbsenceRules.CountAbsences(days, Holidays, requests, DateOnly.FromDateTime(DateTime.Now)) };
        foreach (var day in days)
        {
            var weight = PlanRules.Weight(day.Shift);
            stats.Planned += weight;
            if (day.Attendance?.CheckOutAt != null) stats.Actual += weight;
            stats.Hours += day.Attendance?.Hours ?? 0;
            if (day.Attendance?.IsLate == true) stats.Late++;
            var onLeave = requests.Any(r => r.StartDate <= day.WorkDate && day.WorkDate <= r.EndDate);
            if (day.Attendance == null && onLeave) stats.LeaveDays += weight;
        }
        return stats;
    }

    public string Unit(int studentId) => Units.GetValueOrDefault(studentId, "Atanmadı");
    public string Advisor(int studentId) => Advisors.GetValueOrDefault(studentId, "Atanmadı");
}

// Bir öğrencinin rapor aralığındaki sayıları (gün: tam 1, yarım 0,5)
public class StudentStats
{
    public decimal Planned { get; set; }
    public decimal Actual { get; set; }
    public decimal Hours { get; set; }
    public int Late { get; set; }
    public decimal Absences { get; set; }
    public decimal LeaveDays { get; set; }   // giriş yok, onaylı izin/mazeret/rapor kapsıyor
}
