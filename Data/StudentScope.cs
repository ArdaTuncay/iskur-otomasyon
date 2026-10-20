using System.Security.Claims;
using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Personelin görebileceği öğrenciler (veri kapsamı): Fakülte Yönetimi hepsini, bölüm başkanı kendi bölümündekileri,
// danışman güncel olarak kendisine atanmış öğrencileri görür. Öğrenci verisi okuyan personel sorguları buradan başlar.
// Rol ve bölüm cookie'den değil veritabanından okunur: rol ya da bölüm değişirse kapsam hemen değişir.
public static class StudentScope
{
    public static async Task<IQueryable<Student>> ForAsync(AppDbContext db, ClaimsPrincipal principal)
    {
        var userId = int.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        return Visible(db, user);
    }

    public static IQueryable<Student> Visible(AppDbContext db, User? user)
    {
        if (user == null) return db.Students.Where(s => false);
        if (user.Role == UserRole.Staff) return db.Students;

        if (user.Role == UserRole.DepartmentHead)
        {
            var departmentId = user.DepartmentId;
            return db.Students.Where(s => s.DepartmentId == departmentId);
        }

        if (user.Role == UserRole.Advisor)
        {
            var advisorId = user.Id;
            return db.Students.Where(s => db.AdvisorAssignments
                .Any(a => a.StudentId == s.Id && a.AdvisorUserId == advisorId && a.EndDate == null));
        }

        return db.Students.Where(s => false);   // öğrenci personel listesini göremez
    }
}
