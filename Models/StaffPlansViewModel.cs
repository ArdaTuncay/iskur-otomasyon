namespace IskurOtomasyon.Models;

// Personel Aylık planlar sayfası (/Staff/Plans): filtreler, ayın özeti ve öğrenci başına plan satırları. Tablo değildir.
public class StaffPlansViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public int? DepartmentId { get; set; }
    public string? Status { get; set; }            // "approved", "pending", "rejected", "none" (plan yok) ya da boş (hepsi)
    public string? Query { get; set; }             // öğrenci adı ya da no
    public bool CanFilterDepartment { get; set; }  // yalnız Fakülte Yönetimi bölüm seçer
    public List<Department> Departments { get; set; } = new();

    public string Summary { get; set; } = "";      // "3 öğrenci · 1 onaylı · 2 plan yok" (durum filtresinden önce sayılır)
    public string Legend { get; set; } = "";       // tablonun altındaki kısaltma ve renk açıklaması
    public List<PlanListRow> Rows { get; set; } = new();

    public string MonthTitle => new DateOnly(Year, Month, 1).ToString("MMMM yyyy");

    // Fakülte Yönetimi bekleyen ve onaylı planı, ayın yarından sonraki günü kaldıkça değiştirebilir (StaffPlanEditController)
    public bool CanEditPlans { get; set; }
    public bool IsEditable(PlanListRow row) =>
        CanEditPlans && (row.Status == ApprovalStatus.Pending || row.Status == ApprovalStatus.Approved)
        && new DateOnly(Year, Month, 1).AddMonths(1).AddDays(-1) > DateOnly.FromDateTime(DateTime.Now);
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

// Bir öğrencinin o ayki planı; planı yoksa Status boştur ("Plan yok")
public class PlanListRow
{
    public int StudentId { get; set; }              // "Planı düzenle" bağlantısı için
    public string Name { get; set; } = "";
    public string StudentNo { get; set; } = "";
    public string Department { get; set; } = "";
    public string Unit { get; set; } = "";          // planın birimi (plan anındaki); plan yoksa güncel birim
    public ApprovalStatus? Status { get; set; }
    public string StatusText { get; set; } = "";
    public string ChipClass { get; set; } = "";
    public decimal DayCount { get; set; }           // tam gün 1, yarım gün 0,5
    public decimal Hours { get; set; }              // planlanan saat
    public string Pattern { get; set; } = "";       // haftalık düzen: "Sal, Per · tam gün" ya da "Pzt (öö), Sal, Per (ös)"
    public List<MiniDay> Calendar { get; set; } = new();   // mini takvim; plan yoksa boş
}

// Mini takvimde bir kare: ayın bir iş günü (Pzt–Cum) ya da ay başındaki boşluk. Plan günüyse vardiyası dolu.
// CssClass: is-blank (boşluk), is-full / is-morning / is-afternoon (vardiya), is-lesson (dersli gün).
public class MiniDay
{
    public DateOnly? Date { get; set; }
    public WorkShift? Shift { get; set; }
    public bool HasLesson { get; set; }
    public string Title { get; set; } = "";         // "3 Kasım Salı · Tam gün"
    public string CssClass { get; set; } = "";
}
