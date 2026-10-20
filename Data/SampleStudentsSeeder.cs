using System.Globalization;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Identity;

namespace IskurOtomasyon.Data;

// Demo için 3 örnek öğrenci (tasarımdaki uydurma isimler). Sadece Setup:SampleStudents açıksa ve hiç öğrenci yokken eklenir.
// Tarihler kurulum gününe göre hesaplanır: Elif'in bu ayın onaylı planında bugün çalışma günü var (QR demosu), Mert'in gelecek
// ayın planı onay bekliyor (Onaylar), Zeynep gelecek haftaya izin istemiş ve kayıt formunu henüz doldurmamış. Planlar ve
// girişler Data/SamplePlans.cs'te. Kurulum günü uygun değilse uyarı log'a yazılır.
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
            logger.LogInformation("Kurulum: 3 örnek öğrenci eklendi (101, 102, 103).");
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
        var elif = NewStudent(db, password, term, "101", "Elif Kaya", "Bilgisayar Mühendisliği", EducationType.First, "Öğrenci İşleri");
        var mert = NewStudent(db, password, term, "102", "Mert Yıldız", "Metalurji ve Malzeme Mühendisliği", EducationType.First, "Dekanlık");
        var zeynep = NewStudent(db, password, term, "103", "Zeynep Aydın", "Bilgisayar Mühendisliği", EducationType.Second, "Bilgi İşlem");

        // Elif ve Mert kayıt formunu doldurmuş sayılır; Zeynep'inki eksik (ilk girişte kayıt formu demosu)
        Register(elif, "10000000146", "TR420006100000000012345678", "05550000001");
        Register(mert, "23456789138", "TR270001000000000087654321", "05550000002");

        // Dersler: Elif ve Zeynep'in dersleri çalışma saatinin dışında, Mert'in Pazartesi'si "Yoğun gün"
        AddLesson(db, elif, term, DayOfWeek.Tuesday, "16:00", "18:00", "Mesleki İngilizce");
        AddLesson(db, elif, term, DayOfWeek.Friday, "16:00", "18:00", "Atatürk İlkeleri ve İnkılap Tarihi");
        AddLesson(db, mert, term, DayOfWeek.Monday, "09:00", "12:00", "Malzeme Bilimi");
        AddLesson(db, zeynep, term, DayOfWeek.Wednesday, "17:00", "20:00", "Bilgisayar Ağları");

        // Aylık planlar ve girişler (Elif: bu ayın onaylı planı ve QR demosu; Mert: gelecek ayın bekleyen planı)
        SamplePlans.Add(db, elif, mert, staff, today);

        var nextMonday = WorkDayRules.StartOfWeek(today).AddDays(7);
        // Zeynep: gelecek haftanın Pazartesi–Salı'sı için bekleyen izin talebi
        db.AbsenceRequests.Add(new AbsenceRequest
        {
            Student = zeynep, Type = RequestType.Leave, StartDate = nextMonday, EndDate = nextMonday.AddDays(1), Description = "Ailevi nedenler"
        });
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

    // Kayıt formu bilgileri: T.C. ve IBAN uydurmadır ama kontrol hanelerinden geçer (gerçek kişilere ait değil)
    private static void Register(Student student, string nationalId, string iban, string phone)
    {
        student.NationalId = nationalId;
        student.Iban = iban;
        student.User.Phone = phone;
        student.EnrollmentYear = 2023;
        student.RegisteredAt = DateTime.UtcNow;
    }

    private static void AddLesson(AppDbContext db, Student student, Term term, DayOfWeek day, string start, string end, string title)
    {
        db.Lessons.Add(new Lesson { Student = student, Term = term, DayOfWeek = day, Title = title, StartTime = TimeOnly.Parse(start), EndTime = TimeOnly.Parse(end) });
    }
}
