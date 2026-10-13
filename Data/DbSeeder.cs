using IskurOtomasyon.Models;
using Microsoft.AspNetCore.Identity;

namespace IskurOtomasyon.Data;

// Örnek veriyi ekler. Metotlar veriyi sadece context'e ekler, en sonda tek SaveChanges ile kaydedilir:
// ya hepsi eklenir ya hiçbiri. Bölümler doluysa seed daha önce çalışmıştır, tekrar eklenmez.
public static class DbSeeder
{
    public static void Seed(AppDbContext db, IConfiguration config)
    {
        if (db.Departments.Any()) return;

        var (departments, units, term) = AddBasics(db);
        var (elif, mert, zeynep, staff) = AddUsers(db, config, departments, units);
        AddLessons(db, term, elif, mert, zeynep);
        ActivitySeeder.Add(db, term, elif, staff);
        ActivitySeeder.AddRequests(db, mert, zeynep);
        ExtraStudentsSeeder.Add(db, config, term, staff, departments, units);
        ArchiveSeeder.Add(db, staff, elif, mert, zeynep);

        db.SaveChanges();
    }

    // Bölümler, birimler, aktif dönem ve varsayılan ayarlar
    private static (List<Department> Departments, List<Unit> Units, Term Term) AddBasics(AppDbContext db)
    {
        var departments = new[]
        {
            "Bilgisayar Mühendisliği", "Mekatronik Mühendisliği", "Elektrik-Elektronik Mühendisliği",
            "Makine Mühendisliği", "Metalurji ve Malzeme Mühendisliği"
        }.Select(name => new Department { Name = name }).ToList();

        // Birimler ve günlük kontenjanlar (Personel-Birimler.dc.html'deki örnek değerler)
        var units = new (string Name, int Quota)[]
        {
            ("Elektrik Elektronik Müh.", 14), ("Mekatronik Müh.", 12), ("Malzeme Müh.", 6),
            ("Bilgisayar Müh.", 13), ("Makina Müh.", 12), ("Bilgi İşlem", 7), ("Dekanlık", 10),
            ("Öğrenci İşleri", 8), ("TÜBİTAK", 7), ("İŞKUR", 4), ("Teknisyen", 5), ("Tahakkuk", 4),
            ("Taşınır", 3), ("Evrak Kayıt", 3), ("Personel", 4), ("Dijital Veri Merkezi", 6),
            ("Eğitim Komisyonu", 4), ("İş Sağlığı Güvenliği", 2), ("Sağlık Kültür", 4), ("ARDEK", 4),
            ("İLTEK", 2), ("Sosyal Medya ve Siber Güvenlik", 5)
        }.Select(u => new Unit { Name = u.Name, DailyQuota = u.Quota }).ToList();

        // Aktif dönem (tarihler örnek, Ayarlar ekranından değişecek)
        var term = new Term
        {
            Name = "2026–2027 Güz",
            StartDate = new DateOnly(2026, 9, 21),
            EndDate = new DateOnly(2027, 1, 31),
            IsActive = true
        };

        var settings = new[]
        {
            new Setting { Key = SettingKeys.MinDaysPerWeek, Value = "1" },
            new Setting { Key = SettingKeys.MaxDaysPerWeek, Value = "3" },
            new Setting { Key = SettingKeys.WorkStart, Value = "09:00" },
            new Setting { Key = SettingKeys.WorkEnd, Value = "16:00" },
            new Setting { Key = SettingKeys.QrRefreshSeconds, Value = "30" },
            new Setting { Key = SettingKeys.LateToleranceMinutes, Value = "15" },
            new Setting { Key = SettingKeys.EmailNotifications, Value = "true" },
            new Setting { Key = SettingKeys.WorkDayReminders, Value = "true" },
            new Setting { Key = SettingKeys.LastReminderDate, Value = "" }
        };

        db.AddRange(departments);
        db.AddRange(units);
        db.Add(term);
        db.AddRange(settings);

        return (departments, units, term);
    }

    // Bir personel ve 3 örnek öğrenci. Şifreler appsettings.Development.json'da durur, veritabanına hash'li girer.
    private static (Student Elif, Student Mert, Student Zeynep, User Staff) AddUsers(
        AppDbContext db, IConfiguration config, List<Department> departments, List<Unit> units)
    {
        Student NewStudent(string loginNo, string fullName, string department, EducationType type, string unit) => new()
        {
            User = NewUser(config, UserRole.Student, loginNo, fullName, "DemoPasswords:Student"),
            Department = departments.Single(d => d.Name == department),
            EducationType = type,
            Unit = units.Single(u => u.Name == unit)
        };

        var staff = NewUser(config, UserRole.Staff, "1001", "Demo Personel", "DemoPasswords:Staff");

        // Tasarımdaki örnek öğrenciler (uydurma veri)
        var elif = NewStudent("101", "Elif Kaya", "Bilgisayar Mühendisliği", EducationType.First, "Öğrenci İşleri");
        var mert = NewStudent("102", "Mert Yıldız", "Metalurji ve Malzeme Mühendisliği", EducationType.First, "Dekanlık");
        var zeynep = NewStudent("103", "Zeynep Aydın", "Bilgisayar Mühendisliği", EducationType.Second, "Bilgi İşlem");

        db.Add(staff);
        db.AddRange(elif, mert, zeynep);

        return (elif, mert, zeynep, staff);
    }

    // Demo kullanıcı oluşturur; şifre ayardan okunur ve hash'lenerek saklanır (ExtraStudentsSeeder da kullanır)
    internal static User NewUser(IConfiguration config, UserRole role, string loginNo, string fullName, string passwordKey)
    {
        var password = config[passwordKey]
            ?? throw new InvalidOperationException($"{passwordKey} ayarı bulunamadı (appsettings.Development.json).");
        // E-posta örnek adrestir (example.com gerçek bir kişiye gitmez); bildirimler bu adrese yazılır
        var email = (role == UserRole.Student ? "ogrenci" : "personel") + loginNo + "@example.com";
        var user = new User { Role = role, LoginNo = loginNo, FullName = fullName, Email = email };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        return user;
    }

    // Elif'in programı Ogrenci-Program.dc.html'den; diğer iki öğrenci için kısa örnek programlar
    private static void AddLessons(AppDbContext db, Term term, Student elif, Student mert, Student zeynep)
    {
        Lesson NewLesson(Student student, DayOfWeek day, string start, string end, string title) => new()
        {
            Student = student,
            Term = term,
            DayOfWeek = day,
            StartTime = TimeOnly.Parse(start),
            EndTime = TimeOnly.Parse(end),
            Title = title
        };

        var lessons = new[]
        {
            NewLesson(elif, DayOfWeek.Monday, "09:00", "11:00", "Veri Yapıları ve Algoritmalar"),
            NewLesson(elif, DayOfWeek.Monday, "11:00", "13:00", "Veritabanı Yönetim Sistemleri"),
            NewLesson(elif, DayOfWeek.Monday, "13:00", "16:00", "Nesneye Yönelik Programlama"),
            NewLesson(elif, DayOfWeek.Tuesday, "16:00", "18:00", "Mesleki İngilizce"),
            NewLesson(elif, DayOfWeek.Wednesday, "09:00", "12:00", "Bilgisayar Organizasyonu"),
            NewLesson(elif, DayOfWeek.Wednesday, "12:00", "15:00", "İşletim Sistemleri"),
            NewLesson(elif, DayOfWeek.Friday, "16:00", "18:00", "Atatürk İlkeleri ve İnkılap Tarihi"),

            NewLesson(mert, DayOfWeek.Monday, "09:00", "12:00", "Malzeme Bilimi"),
            NewLesson(mert, DayOfWeek.Thursday, "13:00", "16:00", "Termodinamik"),
            NewLesson(zeynep, DayOfWeek.Monday, "17:00", "20:00", "Yazılım Mühendisliği"),
            NewLesson(zeynep, DayOfWeek.Wednesday, "17:00", "20:00", "Bilgisayar Ağları")
        };

        db.AddRange(lessons);
    }
}
