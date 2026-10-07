using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// Öğrencinin profili: bölümü, öğretim türü ve çalıştığı birim. Giriş bilgileri bağlı olduğu User'dadır.
// Öğrenci numarası ayrıca tutulmaz: User.LoginNo zaten aynı bilgi
[Index(nameof(UserId), IsUnique = true)]
public class Student
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int DepartmentId { get; set; }
    public Department Department { get; set; } = null!;

    public EducationType EducationType { get; set; }

    public int UnitId { get; set; }
    public Unit Unit { get; set; } = null!;
}
