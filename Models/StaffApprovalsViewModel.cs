namespace IskurOtomasyon.Models;

// Personel Onaylar sayfasının göstereceği veriler: controller doldurur, view sadece gösterir. Tablo değildir.
public class StaffApprovalsViewModel
{
    public string Tab { get; set; } = "plan";         // "plan" (aylık planlar) ya da "request" (izin / mazeret)
    public int PendingPlanCount { get; set; }         // sekme başlığındaki sayılar: bekleyen satır sayısı
    public int PendingRequestCount { get; set; }
    public List<ApprovalRow> Rows { get; set; } = new();
    public string? Notice { get; set; }               // örn. başka bir personel kaydı değiştirmişse uyarı

    // "Tümünü onayla" düğmesinin göndereceği kayıtlar: bekleyen ve tarihi geçmemiş satırlar
    public List<ApprovalRow> ApprovableRows => Rows.Where(r => r.Status == ApprovalStatus.Pending && !r.IsExpired).ToList();
    public bool HasApprovable => ApprovableRows.Count > 0;
    public List<int> ApprovableIds => ApprovableRows.SelectMany(r => r.Ids).ToList();
}

// Listedeki bir satır: bir aylık plan ya da bir izin/mazeret talebi (Ids tek kayıt; toplu onay için liste).
public class ApprovalRow
{
    public List<int> Ids { get; set; } = new();
    public string StudentName { get; set; } = "";
    public string Department { get; set; } = "";
    public string? TypeLabel { get; set; }            // sadece talepler için: "İzin", "Mazeret" ya da "Sağlık raporu"
    public RequestType? RequestType { get; set; }     // sadece talepler için (Genel Bakış izin ve mazereti ayrı sayar)
    public string Title { get; set; } = "";
    public string Note { get; set; } = "";
    public ApprovalStatus Status { get; set; }
    public bool CanUndo { get; set; }                 // girişi (Attendance) olan planın kararı geri alınamaz
    public bool HasAttachment { get; set; }           // sadece talepler için: öğrenci belge eklediyse
    public bool IsExpired { get; set; }               // bekleyen ama ayı geçmiş plan: onaylanamaz, sadece reddedilir
    public bool NeedsReason { get; set; }             // plan reddedilirken gerekçe zorunlu (gerekçe kutusu gösterilir)
    public string? LeaveWarning { get; set; }          // izin/mazeret haktan 0 gün düşüyor, ya da bekleyen talep hakkı aşıyor/hakka yaklaştırıyorsa
    // Sadece planlar: "Çalışma tablosunu göster" bağlantısı (öğrenci, yıl, ay); talep satırlarında 0 kalır
    public int StudentId { get; set; }
    public int PlanYear { get; set; }
    public int PlanMonth { get; set; }
}
