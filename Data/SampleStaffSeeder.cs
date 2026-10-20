using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Identity;

namespace IskurOtomasyon.Data;

// Demo için örnek bölüm başkanı (2001 Ahmet Demir) ve danışman (2002 Ayşe Şahin), ikisi de Bilgisayar Mühendisliği'nde
// (uydurma isimler). Sadece Setup:SampleStudents açıksa ve hiç bölüm başkanı/danışman yokken eklenir; örnek öğrenci
// 101 (Elif Kaya) varsa danışmanı Ayşe Şahin olur. Şifre Setup:SamplePassword (örnek öğrencilerle aynı).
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

        // Elif'in danışmanı Ayşe Şahin: danışman ekranında bir öğrenci görünsün
        var elif = db.Students.FirstOrDefault(s => s.User.LoginNo == "101");
        if (elif != null && AdvisorRules.CanAdvise(advisor, elif.DepartmentId))
        {
            db.AdvisorAssignments.Add(new AdvisorAssignment
            {
                Student = elif, AdvisorUser = advisor, AssignedByUser = head, StartDate = DateOnly.FromDateTime(DateTime.Now)
            });
        }
        db.SaveChanges();
        logger.LogInformation("Kurulum: örnek bölüm başkanı (2001) ve danışman (2002) eklendi.");
    }

    private static User NewUser(UserRole role, string loginNo, string name, Department department, string password)
    {
        var user = new User { Role = role, LoginNo = loginNo, FullName = name, DepartmentId = department.Id, Email = $"personel{loginNo}@example.com" };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        return user;
    }
}
