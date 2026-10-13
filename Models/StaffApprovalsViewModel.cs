namespace IskurOtomasyon.Models;

// Personel Onaylar sayfasının göstereceği veriler: controller doldurur, view sadece gösterir. Tablo değildir.
public class StaffApprovalsViewModel
{
    public string Tab { get; set; } = "day";          // "day" (gün seçimleri) ya da "request" (izin / mazeret)
    public int PendingDayCount { get; set; }          // sekme başlığındaki sayılar: bekleyen satır sayısı
    public int PendingRequestCount { get; set; }
    public List<ApprovalRow> Rows { get; set; } = new();
    public string? Notice { get; set; }               // örn. başka bir personel kaydı değiştirmişse uyarı

    // "Tümünü onayla" düğmesinin göndereceği kayıtlar: bekleyen ve tarihi geçmemiş satırlar
    public List<ApprovalRow> ApprovableRows => Rows.Where(r => r.Status == ApprovalStatus.Pending && !r.IsExpired).ToList();
    public bool HasApprovable => ApprovableRows.Count > 0;
    public List<int> ApprovableIds => ApprovableRows.SelectMany(r => r.Ids).ToList();
}

// Listedeki bir satır. Gün seçimlerinde bir öğrencinin bir haftadaki günleri tek satırdır (Ids birden fazla olabilir),
// izin/mazeret talebinde her talep bir satırdır.
public class ApprovalRow
{
    public List<int> Ids { get; set; } = new();
    public string StudentName { get; set; } = "";
    public string Department { get; set; } = "";
    public string? TypeLabel { get; set; }            // sadece talepler için: "İzin" ya da "Mazeret"
    public RequestType? RequestType { get; set; }     // sadece talepler için (Genel Bakış izin ve mazereti ayrı sayar)
    public string Title { get; set; } = "";
    public string Note { get; set; } = "";
    public ApprovalStatus Status { get; set; }
    public bool CanUndo { get; set; }                 // girişi (Attendance) olan günün kararı geri alınamaz
    public bool HasAttachment { get; set; }           // sadece talepler için: öğrenci belge eklediyse
    public bool IsExpired { get; set; }               // bekleyen ama günü geçmiş seçim: onaylanamaz, sadece reddedilir
}
