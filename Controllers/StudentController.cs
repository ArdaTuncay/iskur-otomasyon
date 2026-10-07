using System.Security.Claims;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrenci sayfaları. Her action, Views/Student/ altında aynı adlı sayfayı gösterir.
// [Authorize]: sadece "Student" rolündekiler girebilir; girişsiz ya da başka roldeki giriş sayfasına yönlendirilir.
[Authorize(Roles = "Student")]
public class StudentController : Controller
{
    private readonly AppDbContext _db;

    public StudentController(AppDbContext db)
    {
        _db = db;
    }

    // Ana Sayfa: giriş yapan öğrencinin bugünkü durumu, bu haftanın günleri, aylık saati ve son hareketleri
    public async Task<IActionResult> Index()
    {
        // Girişte cookie'ye yazdığımız kullanıcı numarasından (claim) öğrenciyi buluruz.
        // Include: bağlı tabloları (kullanıcı, bölüm, birim) aynı sorguda getirir.
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var student = await _db.Students
            .Include(s => s.User)
            .Include(s => s.Department)
            .Include(s => s.Unit)
            .FirstOrDefaultAsync(s => s.UserId == userId);
        if (student == null) return Forbid();

        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var today = DateOnly.FromDateTime(DateTime.Now);
        var monday = WorkDayRules.StartOfWeek(today);

        var lessons = await _db.Lessons
            .Where(l => l.StudentId == student.Id && l.Term.IsActive)
            .ToListAsync();

        // Bu haftanın seçimleri (reddedilenler sayılmaz)
        var weekSelections = await _db.WorkDaySelections
            .Where(s => s.StudentId == student.Id && s.WorkDate >= monday && s.WorkDate <= monday.AddDays(6))
            .Where(s => s.Status != ApprovalStatus.Rejected)
            .ToListAsync();

        var todayAttendance = await _db.Attendances
            .FirstOrDefaultAsync(a => a.StudentId == student.Id && a.WorkDate == today);

        // Bu ay çıkışı yapılmış (tamamlanmış) her gün, günlük çalışma saati kadar sayılır
        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var completedDays = await _db.Attendances.CountAsync(a =>
            a.StudentId == student.Id && a.CheckOutAt != null &&
            a.WorkDate >= monthStart && a.WorkDate < monthStart.AddMonths(1));

        var names = student.User.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        var model = new StudentHomeViewModel
        {
            FirstName = names[0],
            Initials = GetInitials(names),
            DepartmentName = student.Department.Name,
            UnitName = student.Unit.Name,
            Today = today,
            IsWorkDayToday = weekSelections.Any(s => s.WorkDate == today && s.Status == ApprovalStatus.Approved),
            TodayStatus = GetCheckStatus(todayAttendance),
            WorkHours = $"{rules.WorkStart:HH:mm} – {rules.WorkEnd:HH:mm}",
            WeekDays = GetWeekDays(monday, weekSelections, lessons, rules),
            SelectedDays = weekSelections.Count,
            MaxDays = rules.MaxDaysPerWeek,
            WorkedHoursThisMonth = completedDays * rules.HoursPerDay,
            RecentActivities = await GetRecentActivities(student.Id)
        };
        return View(model);
    }

    public IActionResult Selection() => View();   // Günlerim (Çalışma Günü Seçimi)
    public IActionResult Qr() => View();          // QR ile Giriş / Çıkış
    public IActionResult Requests() => View();    // Talepler (İzin / Mazeret)
    public IActionResult Profile() => View();     // Profil

    // "Elif Kaya" -> "EK"
    private static string GetInitials(string[] names)
    {
        var initials = names[0].Substring(0, 1);
        if (names.Length > 1)
        {
            initials += names[names.Length - 1].Substring(0, 1);
        }
        return initials.ToUpper();
    }

    private static CheckStatus GetCheckStatus(Attendance? attendance)
    {
        if (attendance == null) return CheckStatus.NotCheckedIn;
        if (attendance.CheckOutAt == null) return CheckStatus.CheckedIn;
        return CheckStatus.CheckedOut;
    }

    // Pazartesi–Cuma için her günün durumu: önce seçim, yoksa ders yoğunluğu, yoksa açık
    private static List<WeekDayItem> GetWeekDays(
        DateOnly monday, List<WorkDaySelection> selections, List<Lesson> lessons, WorkDayRules rules)
    {
        var days = new List<WeekDayItem>();
        for (var i = 0; i < 5; i++)
        {
            var date = monday.AddDays(i);
            var selection = selections.FirstOrDefault(s => s.WorkDate == date);
            var lessonsOfTheDay = lessons.Where(l => l.DayOfWeek == date.DayOfWeek);

            var status = WeekDayStatus.Open;
            if (selection?.Status == ApprovalStatus.Approved) status = WeekDayStatus.Approved;
            else if (selection?.Status == ApprovalStatus.Pending) status = WeekDayStatus.Pending;
            else if (rules.HasLessonConflict(lessonsOfTheDay)) status = WeekDayStatus.Busy;

            days.Add(new WeekDayItem { Date = date, Status = status });
        }
        return days;
    }

    // Son 3 giriş/çıkış hareketi. Her kayıt en fazla iki hareket üretir (giriş ve çıkış).
    private async Task<List<ActivityItem>> GetRecentActivities(int studentId)
    {
        var recentRecords = await _db.Attendances
            .Where(a => a.StudentId == studentId)
            .OrderByDescending(a => a.CheckInAt)
            .Take(3)
            .ToListAsync();

        // Veritabanında zamanlar UTC saklanır, ekranda yerel saat gösterilir
        var activities = new List<ActivityItem>();
        foreach (var record in recentRecords)
        {
            activities.Add(new ActivityItem { Type = "Giriş", Time = record.CheckInAt.ToLocalTime() });
            if (record.CheckOutAt != null)
            {
                activities.Add(new ActivityItem { Type = "Çıkış", Time = record.CheckOutAt.Value.ToLocalTime() });
            }
        }
        return activities.OrderByDescending(a => a.Time).Take(3).ToList();
    }
}
