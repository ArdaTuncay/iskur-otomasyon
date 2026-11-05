namespace IskurOtomasyon.Models;

// Personel Aylık planlar sayfası (/Staff/Plans): filtreler, ayın özeti ve öğrenci başına plan satırları. Tablo değildir.
public class StaffPlansViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public int? DepartmentId { get; set; }
    public int? UnitId { get; set; }               // planın birimi (plan yoksa güncel birim); 5 Kasım, kullanıcı isteği
    public string? Status { get; set; }            // "approved", "pending", "rejected", "none" (plan yok) ya da boş (hepsi)
    public string? Query { get; set; }             // öğrenci adı ya da no
    public bool CanFilterDepartment { get; set; }  // yalnız Fakülte Yönetimi bölüm seçer
    public List<Department> Departments { get; set; } = new();
    public List<Unit> Units { get; set; } = new();

    public string Summary { get; set; } = "";      // "3 öğrenci · 1 onaylı · 2 plan yok" (durum filtresinden önce sayılır)
    public string Legend { get; set; } = "";       // tablonun altındaki kısaltma açıklaması
    public List<PlanListRow> Rows { get; set; } = new();

    public string MonthTitle => new DateOnly(Year, Month, 1).ToString("MMMM yyyy");

    // Fakülte Yönetimi bekleyen ve onaylı planı, ayın yarından sonraki günü kaldıkça değiştirebilir (StaffPlanEditController)
    public bool CanEditPlans { get; set; }
    public bool IsEditable(PlanListRow row) => CanEditPlans && PlanEditable(row.Status, Year, Month);

    public static bool PlanEditable(ApprovalStatus? status, int year, int month) =>
        (status == ApprovalStatus.Pending || status == ApprovalStatus.Approved)
        && new DateOnly(year, month, 1).AddMonths(1).AddDays(-1) > DateOnly.FromDateTime(DateTime.Now);
}

// Fakülte Yönetimi'nin plan düzenleme sayfası: öğrenci ve öğrencinin takvim görünümüyle aynı model
public class StaffPlanEditViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public string StudentNo { get; set; } = "";
    public StudentPlanViewModel Calendar { get; set; } = new();
    public bool Saved { get; set; }
    public string? ErrorMessage { get; set; }
}

// Çalışma tablosu sayfası (StaffPlanViewController): bir öğrencinin bir aylık planı, salt okunur takvim ve planın geçmişi
public class StaffPlanDetailViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public string StudentNo { get; set; } = "";
    public string StatusText { get; set; } = "";
    public string ChipClass { get; set; } = "";
    public string Totals { get; set; } = "";        // "8 gün · 56 saat"
    public string Pattern { get; set; } = "";
    public string Sent { get; set; } = "";          // ilk gönderim
    public string Updated { get; set; } = "";       // son değişiklik
    public string? Decision { get; set; }           // "Demo Personel · 24 Eki 2026 10:00"; karar yoksa boş
    public string? RejectReason { get; set; }
    public bool CanEdit { get; set; }               // Fakülte Yönetimi ve plan düzenlenebilir
    public bool FromApprovals { get; set; }         // Onaylar'dan açıldıysa dönüş düğmesi "Onaylara dön"
    public string? StudentsUrl { get; set; }        // Öğrenciler'den açıldıysa filtreleriyle dönüş adresi ("Öğrencilere dön")
    public StudentPlanViewModel Calendar { get; set; } = new();
}

// Bir öğrencinin o ayki planı; planı yoksa Status boştur ("Plan yok")
public class PlanListRow
{
    public int StudentId { get; set; }              // "Çalışma tablosunu göster" ve "Düzenle" bağlantıları için
    public string Name { get; set; } = "";
    public string StudentNo { get; set; } = "";
    public string Department { get; set; } = "";
    public string Unit { get; set; } = "";          // planın birimi (plan anındaki); plan yoksa güncel birim
    public int? UnitId { get; set; }                // birim filtresi için; birim atanmamışsa boş
    public ApprovalStatus? Status { get; set; }
    public string StatusText { get; set; } = "";
    public string ChipClass { get; set; } = "";
    public decimal DayCount { get; set; }           // tam gün 1, yarım gün 0,5
    public decimal Hours { get; set; }              // planlanan saat
    public List<PlanDay> Days { get; set; } = new();   // tarih sırasıyla; CSV ve Excel dosyasındaki gün sütunları için (PlanExport)
}
