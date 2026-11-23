namespace IskurOtomasyon.Models;

// Personel Onaylar sayfasının göstereceği veriler: controller doldurur, view sadece gösterir. Tablo değildir.
public class StaffApprovalsViewModel
{
    public int PendingPlanCount { get; set; }         // sekme başlığındaki sayı: bekleyen plan sayısı
    public List<ApprovalRow> Rows { get; set; } = new();
    public string? Notice { get; set; }               // örn. başka bir personel kaydı değiştirmişse uyarı

    // "Tümünü onayla" düğmesinin göndereceği kayıtlar: bekleyen ve tarihi geçmemiş satırlar
    public List<ApprovalRow> ApprovableRows => Rows.Where(r => r.Status == ApprovalStatus.Pending && !r.IsExpired).ToList();
    public bool HasApprovable => ApprovableRows.Count > 0;
    public List<int> ApprovableIds => ApprovableRows.SelectMany(r => r.Ids).ToList();
}

// Listedeki bir satır: bir aylık plan (Ids tek kayıt; toplu onay için liste).
public class ApprovalRow
{
    public List<int> Ids { get; set; } = new();
    public string StudentName { get; set; } = "";
    public string Department { get; set; } = "";
    public string Title { get; set; } = "";
    public string Note { get; set; } = "";
    public ApprovalStatus Status { get; set; }
    public bool CanUndo { get; set; }                 // girişi (Attendance) olan planın kararı geri alınamaz
    public bool IsExpired { get; set; }               // bekleyen ama ayı geçmiş plan: onaylanamaz, sadece reddedilir
    // "Çalışma tablosunu göster" bağlantısı (öğrenci, yıl, ay)
    public int StudentId { get; set; }
    public int PlanYear { get; set; }
    public int PlanMonth { get; set; }
}
