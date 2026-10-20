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

    // Ana Sayfa: giriş yapan öğrencinin bugünkü durumu, bu haftanın plan günleri, aylık saati ve son hareketleri
    public async Task<IActionResult> Index()
    {
        // Girişte cookie'ye yazdığımız kullanıcı numarasından (claim) öğrenciyi buluruz.
        // Include: bağlı tabloları (kullanıcı, bölüm) aynı sorguda getirir.
        var userId = CurrentUser.Id(User);
        var student = await _db.Students
            .Include(s => s.User)
            .Include(s => s.Department)
            .FirstOrDefaultAsync(s => s.UserId == userId);
        if (student == null) return Forbid();

        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var today = DateOnly.FromDateTime(DateTime.Now);
        var monday = WorkDayRules.StartOfWeek(today);
        var unit = await CurrentUnit.ForStudentAsync(_db, student.Id);
        var lessons = await _db.Lessons.Where(l => l.StudentId == student.Id && l.Term.IsActive).ToListAsync();

        // Bu haftanın plan günleri (bekleyen ve onaylı planlardan; reddedilen plan sayılmaz)
        var weekDays = await PlanDayQueries.Holding(_db)
            .Include(d => d.MonthlyPlan).Include(d => d.Attendance).Include(d => d.Unit)
            .Where(d => d.MonthlyPlan.StudentId == student.Id && d.WorkDate >= monday && d.WorkDate <= monday.AddDays(6))
            .ToListAsync();
        var todayDay = weekDays.FirstOrDefault(d => d.WorkDate == today && d.MonthlyPlan.Status == ApprovalStatus.Approved);
        var (start, end) = PlanRules.Times(todayDay?.Shift ?? WorkShift.Full, rules);

        var model = new StudentHomeViewModel
        {
            FirstName = student.User.FirstName,
            Initials = student.User.Initials,
            DepartmentName = student.Department.Name,
            UnitName = unit?.Name,   // birimi atanmamışsa boş; view "Birim atanmadı" yazar
            TodayUnitName = todayDay?.Unit.Name,
            Today = today,
            IsWorkDayToday = todayDay != null,
            TodayStatus = GetCheckStatus(todayDay?.Attendance),
            WorkHours = $"{start:HH:mm} – {end:HH:mm}",
            WeekDays = GetWeekDays(monday, weekDays, lessons, rules),
            SelectedDays = weekDays.Sum(d => PlanRules.Weight(d.Shift)),
            MaxDays = rules.MaxDaysPerWeek,
            WorkedHoursThisMonth = await AttendanceHistory.GetWorkedHoursThisMonthAsync(_db, student.Id),
            RecentActivities = await AttendanceHistory.GetRecentActivitiesAsync(_db, student.Id)
        };
        return View(model);
    }

    // Günlerim StudentSelectionController'da, QR StudentQrController'da, Talepler StudentRequestsController'da,
    // Profil StudentProfileController'dadır

    private static CheckStatus GetCheckStatus(Attendance? attendance)
    {
        if (attendance == null) return CheckStatus.NotCheckedIn;
        if (attendance.CheckOutAt == null) return CheckStatus.CheckedIn;
        return CheckStatus.CheckedOut;
    }

    // Pazartesi–Cuma için her günün durumu: önce plan (onaylı / bekliyor), yoksa ders yoğunluğu, yoksa açık
    private static List<WeekDayItem> GetWeekDays(DateOnly monday, List<PlanDay> planDays, List<Lesson> lessons, WorkDayRules rules)
    {
        var days = new List<WeekDayItem>();
        for (var i = 0; i < 5; i++)
        {
            var date = monday.AddDays(i);
            var planDay = planDays.FirstOrDefault(d => d.WorkDate == date);
            var lessonsOfTheDay = lessons.Where(l => l.DayOfWeek == date.DayOfWeek);

            var status = WeekDayStatus.Open;
            if (planDay?.MonthlyPlan.Status == ApprovalStatus.Approved) status = WeekDayStatus.Approved;
            else if (planDay != null) status = WeekDayStatus.Pending;
            else if (rules.HasLessonConflict(lessonsOfTheDay)) status = WeekDayStatus.Busy;

            days.Add(new WeekDayItem { Date = date, Status = status, IsHalfDay = planDay != null && planDay.Shift != WorkShift.Full });
        }
        return days;
    }
}
