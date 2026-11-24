using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Obis;

// OBİS'li modda giriş (24 Kasım): şifreyi OBİS doğrular, rolü bizim veritabanımız belirler. OBİS'te olup bizde kaydı
// olmayan kişi giremez (Fakülte Yönetimi eklemeli). Doğru girişte ad, e-posta ve bölüm OBİS'ten tazelenir.
public static class ObisLogin
{
    public class Result
    {
        public User? User { get; set; }
        public string? Error { get; set; }
    }

    public static async Task<Result> CheckAsync(AppDbContext db, IObisClient obis, UserRole tab, string loginNo, string password)
    {
        bool passwordOk;
        try
        {
            passwordOk = await obis.CheckPasswordAsync(loginNo, password);
        }
        catch (ObisUnavailableException)
        {
            return new Result { Error = "OBİS'e şu an ulaşılamıyor. Biraz sonra tekrar deneyin." };
        }
        // Numara mı şifre mi yanlış olduğunu söylemiyoruz, tek mesaj (Kayıtlı moddaki gibi)
        if (!passwordOk) return new Result { Error = "Numara veya OBİS şifresi hatalı" };

        var user = await UserLookup.FindAsync(db, tab, loginNo);
        if (user == null) return new Result { Error = "OBİS bilgileriniz doğru, ama bu sistemde kaydınız yok. Fakülte Yönetimi ile görüşün." };

        await RefreshAsync(db, obis, user);
        return new Result { User = user };
    }

    // Ad ve e-posta her girişte OBİS'teki hâline getirilir. Bölüm yalnız bizim listemizdeki bir bölümle eşleşirse değişir
    // (öğrencide Students.DepartmentId, personelde Users.DepartmentId); değişiklik işlem kaydına yazılır. OBİS'e o an
    // ulaşılamazsa giriş yine yapılır, bilgiler eski hâliyle kalır.
    private static async Task RefreshAsync(AppDbContext db, IObisClient obis, User user)
    {
        ObisPerson? person;
        try
        {
            person = await obis.FindAsync(user.LoginNo);
        }
        catch (ObisUnavailableException)
        {
            return;
        }
        if (person == null) return;

        user.FullName = person.FullName;
        user.Email = person.Email;
        var department = await ObisDepartments.MatchAsync(db, person.DepartmentName);
        if (department != null)
        {
            await UpdateDepartmentAsync(db, user, department);
        }
        await db.SaveChangesAsync();
    }

    private static async Task UpdateDepartmentAsync(AppDbContext db, User user, Department department)
    {
        if (user.Role == UserRole.Student)
        {
            var student = await db.Students.Include(s => s.Department).FirstOrDefaultAsync(s => s.UserId == user.Id);
            if (student == null || student.DepartmentId == department.Id) return;
            Audit.Add(db, null, "Bölüm OBİS'ten güncellendi", $"{student.Department.Name} → {department.Name}", student);
            student.DepartmentId = department.Id;
            student.Department = department;
            return;
        }
        if (user.Role == UserRole.Staff || user.DepartmentId == department.Id) return;   // Fakülte Yönetimi bölüme bağlı değil
        Audit.Add(db, null, "Bölüm OBİS'ten güncellendi", $"{user.Department?.Name ?? "—"} → {department.Name}");
        user.DepartmentId = department.Id;
        user.Department = department;
    }
}
