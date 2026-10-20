using IskurOtomasyon.Models;

namespace IskurOtomasyon.Data;

// İşlem kaydı (AuditLogs) yazan tek yer: kim, neyi, ne zaman yaptı ve kayıt hangi öğrenciyle ilgili.
// Kayıt sadece eklenir; çağıranın SaveChanges'iyle birlikte yazılır, işlem başarısız olursa kayıt da yazılmaz.
// Öğrenciye bağlı kayıtlar (plan, atama, kişisel veri görüntüleme) o öğrencinin işlem geçmişini oluşturur.
public static class Audit
{
    // userId boşsa işlemi sistem yapmıştır; student verilirse kayıt o öğrenciye bağlanır (yeni eklenen öğrenci de olabilir)
    public static void Add(AppDbContext db, int? userId, string action, string detail, Student? student = null)
    {
        db.AuditLogs.Add(new AuditLog { UserId = userId, Student = student, Action = action, Detail = detail });
    }
}
