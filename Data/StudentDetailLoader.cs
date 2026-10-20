using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrenciler sayfasının sağ panelindeki detay: bilgiler, programdaki durum, maskeli T.C./IBAN, bu ay çalışılan saat,
// devamsızlık, danışman ve haftalık ders yoğunluğu. Liste StudentListLoader'da hazırlanır.
public class StudentDetailLoader
{
    private readonly AppDbContext _db;

    public StudentDetailLoader(AppDbContext db)
    {
        _db = db;
    }

    public async Task<StudentDetail> LoadAsync(Student student, List<WorkDaySelection> weekApproved, DateOnly monday, DateOnly today)
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var lessons = await _db.Lessons.Where(l => l.StudentId == student.Id && l.Term.IsActive).ToListAsync();
        var approved = await _db.WorkDaySelections
            .Where(s => s.StudentId == student.Id && s.Status == ApprovalStatus.Approved && s.Term.IsActive).ToListAsync();   // sadece aktif dönem
        var attendances = await _db.Attendances.Where(a => a.StudentId == student.Id).ToListAsync();
        var holidays = await _db.Holidays.ToListAsync();
        var approvedRequests = await _db.AbsenceRequests
            .Where(r => r.StudentId == student.Id && r.Status == ApprovalStatus.Approved).ToListAsync();
        var lastPeriod = await _db.ProgramPeriods.Where(p => p.StudentId == student.Id)
            .OrderByDescending(p => p.StartDate).FirstOrDefaultAsync();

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
            Advisors = await AdvisorHistory.LoadAsync(_db, student.Id),
            IsActive = lastPeriod != null && lastPeriod.EndDate == null,
            NationalId = PersonalDataRules.MaskNationalId(student.NationalId),
            Iban = PersonalDataRules.MaskIban(student.Iban)
        };
        detail.Advisor = detail.Advisors.FirstOrDefault(a => a.IsCurrent)?.Name ?? "Atanmadı";
        detail.Status = StatusText(lastPeriod);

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

    // "Aktif · 21 Eyl 2026'dan beri" ya da "Pasif · Tamamladı (20 Eki 2026)"
    private static string StatusText(ProgramPeriod? period)
    {
        if (period == null) return "Pasif";
        if (period.EndDate == null) return $"Aktif · {period.StartDate:d MMM yyyy} başladı";
        return $"Pasif · {ProgramPeriodRules.EndKindName(period.EndKind)} ({period.EndDate.Value:d MMM yyyy})";
    }

    // Bu haftanın onaylı günleri: "Salı · Perşembe", yoksa "—" (liste satırları da kullanır)
    public static string WorkDaysText(List<WorkDaySelection> weekApproved, int studentId)
    {
        var names = weekApproved.Where(s => s.StudentId == studentId).Select(s => s.WorkDate.ToString("dddd")).ToList();
        return names.Count > 0 ? string.Join(" · ", names) : "—";
    }
}
