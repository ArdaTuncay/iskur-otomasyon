namespace IskurOtomasyon.Models;

// Personelin öğrenci ekleme / düzenleme formu: formdan gelen alanlar ve açılır listeler. Tablo değildir.
public class StudentFormViewModel
{
    public int? StudentId { get; set; }          // boşsa yeni öğrenci, doluysa düzenleme
    public bool IsNew => StudentId == null;

    public string? FullName { get; set; }
    public string? LoginNo { get; set; }
    public string? Email { get; set; }
    public int DepartmentId { get; set; }
    public EducationType EducationType { get; set; } = EducationType.First;
    public int UnitId { get; set; }

    public List<Department> Departments { get; set; } = new();
    public List<Unit> Units { get; set; } = new();
    public string? Error { get; set; }
}

// Öğrenci eklendikten sonra bir kez gösterilen bilgiler. Geçici şifre hiçbir yere kaydedilmez.
public class StudentCreatedViewModel
{
    public int StudentId { get; set; }
    public string FullName { get; set; } = "";
    public string LoginNo { get; set; } = "";
    public string TemporaryPassword { get; set; } = "";
}
