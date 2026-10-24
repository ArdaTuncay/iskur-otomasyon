namespace IskurOtomasyon.Models;

// Bölümler sayfasının göstereceği veriler: bölüm listesi ve ekleme / ad düzeltme formu. Tablo değildir.
public class StaffDepartmentsViewModel
{
    public List<DepartmentRow> Rows { get; set; } = new();
    public string? SavedMessage { get; set; }   // ekleme ya da düzeltmeden sonra bir kez gösterilir

    // Form: "Yeni bölüm ekle" ya da bir satırdaki "Düzenle" açar; hata olursa girilen ad geri yazılır
    public bool FormOpen { get; set; }
    public int? EditId { get; set; }            // boşsa yeni bölüm, doluysa ad düzeltme
    public string? FormName { get; set; }
    public string? Error { get; set; }
}

public class DepartmentRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Head { get; set; } = "";      // bölüm başkanının adı ya da "—"
    public int ActiveStudents { get; set; }     // açık katılım dönemi olan öğrenciler
}
