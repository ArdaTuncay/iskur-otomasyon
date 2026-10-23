using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Identity;

namespace IskurOtomasyon.Data;

// Demo için örnek bölüm başkanı (2001 Ahmet Demir) ve danışman (2002 Ayşe Şahin), ikisi de Bilgisayar Mühendisliği'nde
// (uydurma isimler). Sadece Setup:SampleStudents açıksa ve hiç bölüm başkanı/danışman yokken eklenir. Bölümün örnek
// öğrencilerine danışman atanır (danışman filtresi ve danışman ekranı dolu olsun); 118 danışmansız kalır, sunumda bölüm
// başkanı atar. Şifre Setup:SamplePassword (örnek öğrencilerle aynı).
public static class SampleStaffSeeder
{
    private const string DepartmentName = "Bilgisayar Mühendisliği";

    public static void Run(AppDbContext db, IConfiguration config, ILogger logger)
    {
        // Daha önce eklenmiş ya da gerçek bölüm başkanı/danışman var, ya da 2001/2002 başka personelde: dokunulmaz
        var personnelExists = db.Users.Any(u => u.Role == UserRole.DepartmentHead || u.Role == UserRole.Advisor
            || (u.Role != UserRole.Student && (u.LoginNo == "2001" || u.LoginNo == "2002")));
        if (personnelExists) return;

        var password = config["Setup:SamplePassword"] ?? "";
        var department = db.Departments.FirstOrDefault(d => d.Name == DepartmentName);
        if (PasswordRules.ValidateNew(password, password) != null || department == null)
        {
            logger.LogWarning("Kurulum: örnek bölüm başkanı ve danışman eklenmedi (Setup:SamplePassword en az 4 karakter olmalı, bölüm olmalı).");
            return;
        }

        var head = NewUser(UserRole.DepartmentHead, "2001", "Ahmet Demir", department, password);
        var advisor = NewUser(UserRole.Advisor, "2002", "Ayşe Şahin", department, password);
        db.Users.AddRange(head, advisor);

        // Ayşe Şahin dört öğrencinin danışmanı; 113'ün danışmanı bölüm başkanının kendisi (bölüm başkanı danışman da olabilir)
        foreach (var studentNo in new[] { "101", "103", "104", "108" })
        {
            Assign(db, studentNo, advisor, head);
        }
        Assign(db, "113", head, head);
        db.SaveChanges();
        logger.LogInformation("Kurulum: örnek bölüm başkanı (2001) ve danışman (2002) eklendi.");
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
