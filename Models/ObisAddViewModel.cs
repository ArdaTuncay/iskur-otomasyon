using IskurOtomasyon.Obis;

namespace IskurOtomasyon.Models;

// OBİS'li modda kişi ekleme ekranı (öğrenci ve personel): numara yazılır, "OBİS'ten getir" ile bilgiler gelir, bölüm
// (ve personelde rol) seçilip eklenir.
public class ObisAddViewModel
{
    public string? LoginNo { get; set; }
    public ObisPerson? Person { get; set; }              // getirildiyse OBİS'teki bilgiler
    public bool CanAdd { get; set; }                     // getirilen kişi eklenebilir (OBİS'te var, bizde yok, türü doğru)
    public int DepartmentId { get; set; }
    public bool DepartmentMatched { get; set; }          // OBİS'teki bölüm listemizdeki bir bölümle eşleşti
    public UserRole Role { get; set; } = UserRole.Advisor;   // yalnız personel ekranında
    public List<Department> Departments { get; set; } = new();
    public string? Error { get; set; }
}
