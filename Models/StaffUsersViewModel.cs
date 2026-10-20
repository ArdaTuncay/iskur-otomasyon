namespace IskurOtomasyon.Models;

// Kullanıcılar sayfasının göstereceği personel hesapları (Fakülte Yönetimi, bölüm başkanı, danışman). Tablo değildir.
public class StaffUsersViewModel
{
    public List<StaffUserRow> Rows { get; set; } = new();
    public string? SavedMessage { get; set; }   // ekleme / düzenlemeden sonra bir kez gösterilir
}

public class StaffUserRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string LoginNo { get; set; } = "";
    public string Role { get; set; } = "";         // "Fakülte Yönetimi", "Bölüm Başkanı", "Danışman"
    public string Department { get; set; } = "";   // Fakülte Yönetimi'nde "—"
    public string Email { get; set; } = "";
}

// Personel hesabı ekleme / düzenleme formu: formdan gelen alanlar ve bölüm listesi. Tablo değildir.
public class UserFormViewModel
{
    public int? UserId { get; set; }               // boşsa yeni kullanıcı, doluysa düzenleme
    public bool IsNew => UserId == null;

    public string? FullName { get; set; }
    public string? LoginNo { get; set; }
    public string? Email { get; set; }
    public UserRole Role { get; set; } = UserRole.Advisor;
    public int DepartmentId { get; set; }          // Fakülte Yönetimi'nde 0 (bölüm yok)

    public List<Department> Departments { get; set; } = new();
    public string? Error { get; set; }
}

// Kullanıcı eklendikten sonra bir kez gösterilen bilgiler. Geçici şifre hiçbir yere kaydedilmez.
public class UserCreatedViewModel
{
    public string FullName { get; set; } = "";
    public string LoginNo { get; set; } = "";
    public string TemporaryPassword { get; set; } = "";
}
