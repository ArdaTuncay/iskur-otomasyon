using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Personel Öğrenciler sayfası: arama/filtre sonucunu, tablo satırlarını ve seçili öğrencinin detayını hazırlar.
public class StudentListLoader
{
    private readonly AppDbContext _db;

    public StudentListLoader(AppDbContext db)
    {
        _db = db;
    }

    // visible: giriş yapan personelin görebileceği öğrenciler (StudentScope); arama ve filtreler bunun içinde yapılır
    public async Task<StaffStudentsViewModel> LoadAsync(IQueryable<Student> visible, string? query, int? unitId, int? departmentId, int? education, int? id)
    {
        var model = new StaffStudentsViewModel { Query = query, UnitId = unitId, DepartmentId = departmentId, Education = education };

        // Filtre seçenekleri: birimler Türkçe alfabe sırasıyla, bölümler kayıt sırasıyla
        model.Units = (await _db.Units.ToListAsync()).OrderBy(u => u.Name, TurkishText.Comparer).ToList();
        model.Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync();

        // Arama ve filtreler sunucuda, adım adım uygulanır
        var students = visible.Include(s => s.User).Include(s => s.Department).Include(s => s.Unit).AsQueryable();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var text = query.Trim();
            students = students.Where(s => s.User.FullName.Contains(text) || s.User.LoginNo.Contains(text));
        }
        if (unitId != null) students = students.Where(s => s.UnitId == unitId);
        if (departmentId != null) students = students.Where(s => s.DepartmentId == departmentId);
        if (education != null)
        {
            var type = (EducationType)education.Value;
            students = students.Where(s => s.EducationType == type);
        }
        var results = await students.OrderBy(s => s.Id).ToListAsync();
        model.TotalCount = results.Count;

        // Bu haftanın onaylı günleri ve süren/gelecek izin-mazeret talepleri (durum çipi için)
        var today = DateOnly.FromDateTime(DateTime.Now);
        var monday = WorkDayRules.StartOfWeek(today);
        var weekApproved = await _db.WorkDaySelections
            .Where(s => s.Status == ApprovalStatus.Approved && s.WorkDate >= monday && s.WorkDate <= monday.AddDays(6))
            .OrderBy(s => s.WorkDate)
            .ToListAsync();
        var openRequests = await _db.AbsenceRequests
            .Where(r => (r.Status == ApprovalStatus.Pending || r.Status == ApprovalStatus.Approved) && r.EndDate >= today)
            .ToListAsync();

        // Seçili öğrenci: adresteki id sonuçlar içindeyse o, değilse listedeki ilk öğrenci
        var selected = results.FirstOrDefault(s => s.Id == id) ?? results.FirstOrDefault();

        foreach (var student in results.Take(StaffStudentsViewModel.MaxRows))
        {
            var row = new StudentListRow
            {
                Id = student.Id,
                Name = student.User.FullName,
                Department = student.Department.Name,
                Unit = student.Unit?.Name ?? "Atanmadı",
                WorkDays = WorkDaysText(weekApproved, student.Id),
                Status = "Aktif",
                ChipClass = "chip--success",
                IsSelected = student == selected
            };
            if (openRequests.Any(r => r.StudentId == student.Id && r.Type == RequestType.Leave))
            {
                row.Status = "İzin talebi";
                row.ChipClass = "chip--warning";
            }
            else if (openRequests.Any(r => r.StudentId == student.Id && r.Type == RequestType.Excuse))
            {
                row.Status = "Mazeret var";
                row.ChipClass = "chip--warning";
            }
            model.Rows.Add(row);
        }

        if (selected != null)
        {
            model.Selected = await GetDetailAsync(selected, weekApproved, monday, today);
        }
        return model;
    }

    // Sağ paneldeki detay: bilgiler, bu ay çalışılan saat, devamsızlık ve haftalık ders yoğunluğu
    private async Task<StudentDetail> GetDetailAsync(Student student, List<WorkDaySelection> weekApproved, DateOnly monday, DateOnly today)
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var lessons = await _db.Lessons.Where(l => l.StudentId == student.Id && l.Term.IsActive).ToListAsync();
        var approved = await _db.WorkDaySelections
            .Where(s => s.StudentId == student.Id && s.Status == ApprovalStatus.Approved && s.Term.IsActive).ToListAsync();   // sadece aktif dönem
        var attendances = await _db.Attendances.Where(a => a.StudentId == student.Id).ToListAsync();
        var holidays = await _db.Holidays.ToListAsync();
        var approvedRequests = await _db.AbsenceRequests
            .Where(r => r.StudentId == student.Id && r.Status == ApprovalStatus.Approved).ToListAsync();

        var detail = new StudentDetail
        {
            Id = student.Id,
            Initials = student.User.Initials,
            Name = student.User.FullName,
            StudentNo = student.User.LoginNo,
            Department = student.Department.Name,
            Education = student.EducationType == EducationType.First ? "1. Öğretim" : "2. Öğretim",
            Unit = student.Unit?.Name ?? "Atanmadı",
            WorkDays = WorkDaysText(weekApproved, student.Id),
            WorkedHours = await AttendanceHistory.GetWorkedHoursThisMonthAsync(_db, student.Id, rules.HoursPerDay),
            Absences = AbsenceRules.CountAbsences(approved, attendances, holidays, approvedRequests, today),
            Advisors = await AdvisorHistory.LoadAsync(_db, student.Id)
        };
        detail.Advisor = detail.Advisors.FirstOrDefault(a => a.IsCurrent)?.Name ?? "Atanmadı";

        // Pazartesi–Cuma: dersi çalışma saatiyle çakışıyorsa Yoğun, bu hafta onaylıysa Çalışma, değilse Müsait
        for (var i = 0; i < 5; i++)
        {
            var date = monday.AddDays(i);
            var day = new DensityDay { DayName = date.ToString("ddd"), Label = "Müsait", CssClass = "density--free" };
            if (rules.HasLessonConflict(lessons.Where(l => l.DayOfWeek == date.DayOfWeek)))
            {
                day.Label = "Yoğun";
                day.CssClass = "density--busy";
            }
            else if (weekApproved.Any(s => s.StudentId == student.Id && s.WorkDate == date))
            {
                day.Label = "Çalışma";
                day.CssClass = "density--work";
            }
            detail.Week.Add(day);
        }
        return detail;
    }

    // Bu haftanın onaylı günleri: "Salı · Perşembe", yoksa "—"
    private static string WorkDaysText(List<WorkDaySelection> weekApproved, int studentId)
    {
        var names = weekApproved.Where(s => s.StudentId == studentId).Select(s => s.WorkDate.ToString("dddd")).ToList();
        return names.Count > 0 ? string.Join(" · ", names) : "—";
    }
}
