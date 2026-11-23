using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Öğrenciler sayfasının sağ panelindeki detay: bilgiler, programdaki durum, maskeli T.C./IBAN, bu ay çalışılan saat,
// devamsızlık ve izin hakkı (katılım dönemine göre, uyarısıyla), danışman ve haftalık ders yoğunluğu. Liste StudentListLoader'da hazırlanır.
public class StudentDetailLoader
{
    private readonly AppDbContext _db;

    public StudentDetailLoader(AppDbContext db)
    {
        _db = db;
    }

    // weekApproved: bu haftanın onaylı plan günleri (liste ile ortak); unitName: güncel birim ya da "Atanmadı"
    public async Task<StudentDetail> LoadAsync(Student student, List<PlanDay> weekApproved, DateOnly monday, DateOnly today, string unitName)
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var lessons = await _db.Lessons.Where(l => l.StudentId == student.Id && l.Term.IsActive).ToListAsync();
        var standing = (await StudentStandings.LoadAsync(_db, new List<int> { student.Id }, rules))[student.Id];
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
            Unit = unitName,
            WorkDays = WorkDaysText(weekApproved, student.Id),
            WorkedHours = await AttendanceHistory.GetWorkedHoursThisMonthAsync(_db, student.Id),
            Absences = $"{standing.Absences:0.#} / {standing.AbsenceLimit} gün",
            Leave = $"kalan {standing.Leave.Remaining:0.#} / {standing.Leave.Allowance} gün",
            ProgramDays = await ProgramDays.RemainingTextAsync(_db, student.Id, today, rules),
            Warning = standing.Warning,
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
            else if (weekApproved.Any(d => d.MonthlyPlan.StudentId == student.Id && d.WorkDate == date))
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

    // Bu haftanın onaylı plan günleri: "Salı · Perşembe (½)", yoksa "—"; ½ yarım gün (liste satırları da kullanır)
    public static string WorkDaysText(List<PlanDay> weekApproved, int studentId)
    {
        var names = weekApproved.Where(d => d.MonthlyPlan.StudentId == studentId)
            .Select(d => d.WorkDate.ToString("dddd") + (d.Shift == WorkShift.Full ? "" : " (½)")).ToList();
        return names.Count > 0 ? string.Join(" · ", names) : "—";
    }
}
