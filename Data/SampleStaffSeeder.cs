using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Identity;

namespace IskurOtomasyon.Data;

// Demo için her bölüme bir örnek bölüm başkanı ve bir danışman (uydurma isimler; 5 Kasım, kullanıcı isteği: 5 bölüm başkanı,
// 5 danışman). Numaralar bölüm sırasıyla: başkan tek (2001, 2003 …), danışman çift (2002, 2004 …). Sadece Setup:SampleStudents
// açıksa ve hiç bölüm başkanı/danışman yokken eklenir. Danışman kendi bölümünün örnek öğrencilerine atanır; Bilgisayar
// Mühendisliği'nde 113'ün danışmanı bölüm başkanının kendisi, 118 danışmansız kalır (sunumda bölüm başkanı atar).
// Şifre Setup:SamplePassword (örnek öğrencilerle aynı).
public static class SampleStaffSeeder
{
    private static readonly (string Department, string HeadNo, string HeadName, string AdvisorNo, string AdvisorName, string[] AdvisorStudents, string[] HeadStudents)[] Departments =
    {
        ("Bilgisayar Mühendisliği", "2001", "Ahmet Demir", "2002", "Ayşe Şahin", new[] { "101", "103", "104", "108" }, new[] { "113" }),
        ("Mekatronik Mühendisliği", "2003", "Mustafa Koçak", "2004", "Zehra Yıldırım", new[] { "107", "112", "117" }, new string[0]),
        ("Elektrik-Elektronik Mühendisliği", "2005", "Hasan Erdem", "2006", "Seda Kaplan", new[] { "105", "110", "115", "119" }, new string[0]),
        ("Makine Mühendisliği", "2007", "Murat Şen", "2008", "Ömer Aksoy", new[] { "106", "111", "116", "120" }, new string[0]),
        ("Metalurji ve Malzeme Mühendisliği", "2009", "Kemal Uçar", "2010", "Nur Tekin", new[] { "102", "109", "114" }, new string[0])
    };

    public static void Run(AppDbContext db, IConfiguration config, ILogger logger)
    {
        // Daha önce eklenmiş ya da gerçek bölüm başkanı/danışman var, ya da numaralardan biri başka personelde: dokunulmaz
        var numbers = new List<string>();
        foreach (var entry in Departments)
        {
            numbers.Add(entry.HeadNo);
            numbers.Add(entry.AdvisorNo);
        }
        var personnelExists = db.Users.Any(u => u.Role == UserRole.DepartmentHead || u.Role == UserRole.Advisor
            || (u.Role != UserRole.Student && numbers.Contains(u.LoginNo)));
        if (personnelExists) return;

        var password = config["Setup:SamplePassword"] ?? "";
        if (PasswordRules.ValidateNew(password, password) != null)
        {
            logger.LogWarning("Kurulum: örnek birim yetkilileri ve sorumlu personel eklenmedi (Setup:SamplePassword en az 4 karakter olmalı).");
            return;
        }

        foreach (var entry in Departments)
        {
            var department = db.Departments.FirstOrDefault(d => d.Name == entry.Department);
            if (department == null) continue;   // bölüm silinmiş ya da adı değişmiş

            var head = NewUser(UserRole.DepartmentHead, entry.HeadNo, entry.HeadName, department, password);
            var advisor = NewUser(UserRole.Advisor, entry.AdvisorNo, entry.AdvisorName, department, password);
            db.Users.AddRange(head, advisor);
            foreach (var studentNo in entry.AdvisorStudents)
            {
                Assign(db, studentNo, advisor, head);
            }
            foreach (var studentNo in entry.HeadStudents)
            {
                Assign(db, studentNo, head, head);   // bölüm başkanı danışman da olabilir
            }
        }
        db.SaveChanges();
        logger.LogInformation("Kurulum: örnek birim yetkilileri (2001–2009, tek) ve sorumlu personel (2002–2010, çift) eklendi.");
    }

    // Öğrenci yoksa ya da danışman öğrencinin bölümünden değilse atama yapılmaz (AdvisorRules)
    private static void Assign(AppDbContext db, string studentNo, User advisor, User head)
    {
        var student = db.Students.FirstOrDefault(s => s.User.LoginNo == studentNo);
        if (student == null || !AdvisorRules.CanAdvise(advisor, student.DepartmentId)) return;
        db.AdvisorAssignments.Add(new AdvisorAssignment
        {
            Student = student, AdvisorUser = advisor, AssignedByUser = head, StartDate = DateOnly.FromDateTime(DateTime.Now)
        });
    }

    private static User NewUser(UserRole role, string loginNo, string name, Department department, string password)
    {
        var user = new User { Role = role, LoginNo = loginNo, FullName = name, DepartmentId = department.Id, Email = $"personel{loginNo}@example.com" };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        return user;
    }
}
