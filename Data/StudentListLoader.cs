using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Personel Öğrenciler sayfası: arama/filtre sonucunu ve tablo satırlarını hazırlar. Seçili öğrencinin detayı StudentDetailLoader'da.
public class StudentListLoader
{
    private readonly AppDbContext _db;

    public StudentListLoader(AppDbContext db)
    {
        _db = db;
    }

    // visible: giriş yapan personelin görebileceği öğrenciler (StudentScope); arama ve filtreler bunun içinde yapılır
    public async Task<StaffStudentsViewModel> LoadAsync(IQueryable<Student> visible, string? query, int? unitId, int? departmentId, int? advisorId, int? education, int? status, int? id)
    {
        var model = new StaffStudentsViewModel { Query = query, UnitId = unitId, DepartmentId = departmentId, AdvisorId = advisorId, Education = education, Status = status };

        // Filtre seçenekleri: birimler Türkçe alfabe sırasıyla, bölümler kayıt sırasıyla, danışmanlar kapsamdaki öğrencilerinkiler
        model.Units = (await _db.Units.ToListAsync()).OrderBy(u => u.Name, TurkishText.Comparer).ToList();
        model.Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync();
        model.Advisors = await AdvisorHistory.CurrentAdvisorsAsync(_db, visible);

        // Arama ve filtreler sunucuda, adım adım uygulanır
        var students = visible.Include(s => s.User).Include(s => s.Department).AsQueryable();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var text = query.Trim();
            students = students.Where(s => s.User.FullName.Contains(text) || s.User.LoginNo.Contains(text));
        }
        if (unitId != null) students = students.Where(s => s.UnitAssignments.Any(a => a.EndDate == null && a.UnitId == unitId));
        if (departmentId != null) students = students.Where(s => s.DepartmentId == departmentId);
        if (advisorId != null)
        {
            students = students.Where(s => _db.AdvisorAssignments.Any(a => a.StudentId == s.Id && a.AdvisorUserId == advisorId && a.EndDate == null));
        }
        if (education != null)
        {
            var type = (EducationType)education.Value;
            students = students.Where(s => s.EducationType == type);
        }
        // Durum: 1 = aktif (açık katılım dönemi var), 2 = pasif
        if (status == 1) students = students.Where(s => _db.ProgramPeriods.Any(p => p.StudentId == s.Id && p.EndDate == null));
        if (status == 2) students = students.Where(s => !_db.ProgramPeriods.Any(p => p.StudentId == s.Id && p.EndDate == null));
        var results = await students.OrderBy(s => s.Id).ToListAsync();
        model.TotalCount = results.Count;

        // Bu haftanın onaylı günleri ve bugünkü/gelecek izinler (durum çipi için)
        var today = DateOnly.FromDateTime(DateTime.Now);
        var monday = WorkDayRules.StartOfWeek(today);
        var weekApproved = await PlanDayQueries.ApprovedThisWeekAsync(_db, monday);
        var planned = await _db.MonthlyPlans.Where(p => p.Year == today.Year && p.Month == today.Month && p.Days.Any())
            .Select(p => p.StudentId).ToListAsync();   // bu ay planı olanlar (5 Kasım, kullanıcı isteği)
        var unitNames = await CurrentUnit.NamesAsync(_db);
        var comingLeaves = await LeaveData.Active(_db).Where(l => l.Date >= today).ToListAsync();
        var activeIds = await _db.ProgramPeriods.Where(p => p.EndDate == null).Select(p => p.StudentId).ToListAsync();
        var shown = results.Take(StaffStudentsViewModel.MaxRows).ToList();
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var standings = await StudentStandings.LoadAsync(_db, shown.Select(s => s.Id).ToList(), rules);

        // Seçili öğrenci: adresteki id sonuçlar içindeyse o, değilse listedeki ilk öğrenci
        var selected = results.FirstOrDefault(s => s.Id == id) ?? results.FirstOrDefault();

        foreach (var student in shown)
        {
            var row = new StudentListRow
            {
                Id = student.Id,
                Name = student.User.FullName,
                Department = student.Department.Name,
                Unit = unitNames.GetValueOrDefault(student.Id, "Atanmadı"),
                HasPlanThisMonth = planned.Contains(student.Id),
                Status = "Aktif",
                ChipClass = "chip--success",
                IsSelected = student == selected
            };
            if (!activeIds.Contains(student.Id))
            {
                row.Status = "Pasif";
                row.ChipClass = "chip--muted";
            }
            else if (standings[student.Id].Warning != null)
            {
                row.Status = standings[student.Id].Warning!;
                row.ChipClass = standings[student.Id].ChipClass;
            }
            else if (comingLeaves.Any(l => l.StudentId == student.Id && l.Date == today))
            {
                row.Status = "Bugün izinli";
                row.ChipClass = "chip--warning";
            }
            else if (comingLeaves.Any(l => l.StudentId == student.Id))
            {
                row.Status = "İzin var";   // ileri tarihli izin (19 Kasım: tasarımdaki "İzin talebi" / "Mazeret var" yerine)
                row.ChipClass = "chip--warning";
            }
            model.Rows.Add(row);
        }

        if (selected != null)
        {
            model.Selected = await new StudentDetailLoader(_db).LoadAsync(selected, weekApproved, monday, today, unitNames.GetValueOrDefault(selected.Id, "Atanmadı"));
        }
        return model;
    }
}
