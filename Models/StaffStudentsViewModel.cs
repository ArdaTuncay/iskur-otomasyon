namespace IskurOtomasyon.Models;

// Personel Öğrenciler sayfasının göstereceği veriler: StudentListLoader doldurur, view sadece gösterir. Tablo değildir.
public class StaffStudentsViewModel
{
    public const int MaxRows = 25;

    // Arama ve filtreler (GET formunda korunur)
    public string? Query { get; set; }
    public int? UnitId { get; set; }
    public int? DepartmentId { get; set; }
    public int? AdvisorId { get; set; }      // güncel danışmanı bu kullanıcı olanlar
    public int? Education { get; set; }      // 1 = 1. Öğretim, 2 = 2. Öğretim
    public int? Status { get; set; }         // 1 = aktif, 2 = pasif, boş = hepsi
    public List<Unit> Units { get; set; } = new();
    public List<Department> Departments { get; set; } = new();
    public List<User> Advisors { get; set; } = new();

    public List<StudentListRow> Rows { get; set; } = new();
    public int TotalCount { get; set; }
    public StudentDetail? Selected { get; set; }   // sağ panel; sonuç yoksa boş
    public string? SavedMessage { get; set; }      // düzenleme kaydedildikten sonra bir kez gösterilir
    public string? ErrorMessage { get; set; }      // toplu birim atama yapılamadıysa bir kez gösterilir
    public bool SelectMode { get; set; }           // "Seç" ile açılan toplu birim atama hâli (yalnız Fakülte Yönetimi)
    public bool CanEdit { get; set; }              // "Yeni öğrenci" ve "Bilgileri düzenle" yalnız Fakülte Yönetimi'nde
    public bool IsAdvisorOfSelected { get; set; }   // seçili öğrencinin güncel danışmanı: devamsızlık bildirebilir
    public bool CanAssignAdvisor { get; set; }     // "Danışman ata" yalnız bölüm başkanında (kendi bölümünün öğrencileri)
}

public class StudentListRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Department { get; set; } = "";
    public string Unit { get; set; } = "";
    public bool HasPlanThisMonth { get; set; }     // "Çalışma günleri" sütununda "Çalışma tablosunu göster" düğmesi; yoksa "—"
    public string Status { get; set; } = "";       // "Aktif", "Bugün izinli", "İzin var", uyarı ya da "Pasif"
    public string ChipClass { get; set; } = "";
    public bool IsSelected { get; set; }
}

public class StudentDetail
{
    public int Id { get; set; }                    // "Bilgileri düzenle" bağlantısı için
    public string Initials { get; set; } = "";
    public string Name { get; set; } = "";
    public string StudentNo { get; set; } = "";
    public string Department { get; set; } = "";
    public string Education { get; set; } = "";
    public string Unit { get; set; } = "";
    public string WorkDays { get; set; } = "";
    public decimal WorkedHours { get; set; }
    public string Absences { get; set; } = "";                 // "2 / 5 gün" (katılım dönemi, yarım gün 0,5)
    public string Leave { get; set; } = "";                    // "kalan 8 / 10 gün"
    public string ProgramDays { get; set; } = "";              // İŞKUR boyunca 140 gün: "kalan 120 / 140 gün" (19 Kasım)
    public string? Warning { get; set; }                       // "Devamsızlığa yaklaştı" vb., yoksa boş
    public List<DensityDay> Week { get; set; } = new();
    public string Advisor { get; set; } = "";                  // güncel danışman ya da "Atanmadı"
    public string Status { get; set; } = "";                   // "Aktif · 21 Eyl 2026 başladı" ya da "Pasif · Tamamladı (...)"
    public bool IsActive { get; set; }
    public string NationalId { get; set; } = "";               // maskeli: "*******0146" (yalnız Fakülte Yönetimi'ne gösterilir)
    public string Iban { get; set; } = "";                     // maskeli
    public List<HistoryRow> Advisors { get; set; } = new();    // danışman geçmişi, en yeni önce
}

// Geçmiş listelerinde bir satır (danışman, birim, katılım dönemi): ad/açıklama ve tarih aralığı
public class HistoryRow
{
    public string Name { get; set; } = "";
    public string Period { get; set; } = "";
    public bool IsCurrent { get; set; }
}

// Haftalık ders yoğunluğu şeridinde bir gün: "Pzt" + "Yoğun" / "Çalışma" / "Müsait"
public class DensityDay
{
    public string DayName { get; set; } = "";
    public string Label { get; set; } = "";
    public string CssClass { get; set; } = "";
}
