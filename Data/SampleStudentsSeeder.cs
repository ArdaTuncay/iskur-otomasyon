using System.Globalization;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Demo için 20 örnek öğrenci (101–120, liste SampleRoster'da; uydurma isimler). Hepsinin kayıt formu dolu, şifreleri aynı
// (Setup:SamplePassword). Sadece Setup:SampleStudents açıksa ve hiç öğrenci yokken eklenir. Tarihler kurulum gününe göre:
// Elif'in bu ayın onaylı planında bugün çalışma günü var (QR demosu), Mert'in gelecek ayın planı onay bekliyor (Onaylar),
// Zeynep'in bu ay planı yok; 104–120'den biri gelecek bir gününe izin almış. Planlar ve girişler SamplePlans'ta (Elif, Mert) ve SampleWorkPlans'ta
// (104–120). Kurulum günü uygun değilse uyarı log'a yazılır.
public static class SampleStudentsSeeder
{
    private static readonly CultureInfo Turkish = new("tr-TR");

    public static List<string> Run(AppDbContext db, IConfiguration config, ILogger logger, DateOnly today)
    {
        var warnings = new List<string>();
        if (db.Students.Any()) return warnings;   // daha önce eklenmiş ya da gerçek öğrenciler var: dokunulmaz

        var password = config["Setup:SamplePassword"] ?? "";
        var term = db.Terms.FirstOrDefault(t => t.IsActive);
        var staff = db.Users.FirstOrDefault(u => u.Role == UserRole.Staff);
        if (PasswordRules.ValidateNew(password, password) != null)
        {
            warnings.Add("Örnek öğrenciler eklenmedi: Setup:SamplePassword en az 4 karakter olmalı.");
        }
        else if (term == null || staff == null)
        {
            warnings.Add("Örnek öğrenciler eklenmedi: önce aktif dönem ve personel hesabı oluşmalı.");
        }
        else
        {
            AddWarningsForDay(db, term, today, warnings);
            AddStudents(db, password, term, staff, today);
            db.SaveChanges();
            AddSampleLeave(db, today);
            db.SaveChanges();
            logger.LogInformation("Kurulum: {Count} örnek öğrenci eklendi (101–120).", SampleRoster.Students.Length);
        }

        foreach (var warning in warnings)
        {
            logger.LogWarning("Kurulum: {Warning}", warning);
        }
        return warnings;
    }

    // Elif'in "bugün" onaylı günü QR demosu içindir; gün hafta sonu, tatil ya da dönem dışıysa demo gerçekçi olmaz
    private static void AddWarningsForDay(AppDbContext db, Term term, DateOnly today, List<string> warnings)
    {
        var dayName = today.ToString("dddd", Turkish);
        if (today.DayOfWeek == DayOfWeek.Saturday || today.DayOfWeek == DayOfWeek.Sunday)
        {
            warnings.Add($"Kurulum günü hafta sonu ({dayName}): Elif Kaya'nın bugünkü onaylı günü hafta sonuna düştü. Kurulumu demo gününün sabahı yapın.");
        }
        var holiday = WorkDayRules.FindHoliday(today, db.Holidays.ToList());
        if (holiday != null)
        {
            warnings.Add($"Kurulum günü tatil ({holiday.Name}): Elif Kaya'nın bugünkü onaylı günü tatile düştü.");
        }
        if (today < term.StartDate || today > term.EndDate)
        {
            warnings.Add($"Kurulum günü aktif dönemin ({term.Name}) dışında: Setup:TermStart / TermEnd ayarlarını kontrol edin.");
        }
    }

    private static void AddStudents(AppDbContext db, string password, Term term, User staff, DateOnly today)
    {
        var students = new List<Student>();
        foreach (var entry in SampleRoster.Students)
        {
            var student = NewStudent(db, password, term, entry.No, entry.Name, entry.Department, entry.Education, entry.Unit);
            SampleRoster.Register(student, int.Parse(entry.No));   // hepsinin kayıt formu dolu (kullanıcı isteği)
            students.Add(student);
        }
        var elif = students[0];
        var mert = students[1];
        var zeynep = students[2];

        // Dersler: Elif ve Zeynep'in dersleri çalışma saatinin dışında, Mert'in Pazartesi'si "Yoğun gün"
        AddLesson(db, elif, term, DayOfWeek.Tuesday, "16:00", "18:00", "Mesleki İngilizce");
        AddLesson(db, elif, term, DayOfWeek.Friday, "16:00", "18:00", "Atatürk İlkeleri ve İnkılap Tarihi");
        AddLesson(db, mert, term, DayOfWeek.Monday, "09:00", "12:00", "Malzeme Bilimi");
        AddLesson(db, zeynep, term, DayOfWeek.Wednesday, "17:00", "20:00", "Bilgisayar Ağları");

        // Aylık planlar ve girişler: Elif bu ayın onaylı planı ve QR demosu, Mert gelecek ayın bekleyen planı (SamplePlans);
        // 104–120 geçen ay ve bu ay onaylı planlar ve demo durumları (SampleWorkPlans). Zeynep'in planı yok: sunumda plan girer.
        SamplePlans.Add(db, elif, mert, staff, today);
        SampleWorkPlans.Add(db, students.Skip(3).ToList(), term, staff, today);
    }

    // Örnek izin (19 Kasım: izin onay beklemez): bu ayın onaylı planında bugünden sonra en az iki günü olan ilk örnek öğrenci
    // (104–120) ilk gelecek gününe izin almış görünür; ikinci gün çalışma günü kalır. Böyle bir öğrenci yoksa izin eklenmez.
    private static void AddSampleLeave(AppDbContext db, DateOnly today)
    {
        var futureDays = PlanDayQueries.Approved(db).Include(d => d.MonthlyPlan.Student.User)
            .Where(d => d.WorkDate > today && d.WorkDate.Year == today.Year && d.WorkDate.Month == today.Month)
            .ToList();
        var candidate = futureDays.Where(d => int.Parse(d.MonthlyPlan.Student.User.LoginNo) >= 104)
            .GroupBy(d => d.MonthlyPlan.Student)
            .Where(g => g.Count() >= 2)
            .OrderBy(g => g.Key.User.LoginNo)
            .FirstOrDefault();
        if (candidate == null) return;
        var first = candidate.OrderBy(d => d.WorkDate).First();
        db.Leaves.Add(new Leave { Student = candidate.Key, Date = first.WorkDate, Days = PlanRules.Weight(first.Shift) });
    }

    private static Student NewStudent(AppDbContext db, string password, Term term, string loginNo, string name,
        string department, EducationType type, string unit)
    {
        var user = new User { Role = UserRole.Student, LoginNo = loginNo, FullName = name, Email = $"ogrenci{loginNo}@example.com" };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        var student = new Student { User = user, EducationType = type };
        student.Department = db.Departments.First(d => d.Name == department);
        db.Students.Add(student);
        db.UnitAssignments.Add(new UnitAssignment { Student = student, Unit = db.Units.First(u => u.Name == unit), StartDate = term.StartDate });
        db.ProgramPeriods.Add(new ProgramPeriod { Student = student, StartDate = term.StartDate });   // dönem başından beri programda (aktif)
        return student;
    }

    private static void AddLesson(AppDbContext db, Student student, Term term, DayOfWeek day, string start, string end, string title)
    {
        db.Lessons.Add(new Lesson { Student = student, Term = term, DayOfWeek = day, Title = title, StartTime = TimeOnly.Parse(start), EndTime = TimeOnly.Parse(end) });
    }
}
