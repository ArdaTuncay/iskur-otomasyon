namespace IskurOtomasyon.Models;

// Öğrenci QR sayfasının göstereceği veriler. Sayfa dört durumdan birinde olur:
// yönerge (varsayılan), onay bekleyen okutma (Confirm), kayıt sonucu (Result) ya da hata (Error).
public class StudentQrViewModel
{
    public string WorkHours { get; set; } = "";
    public int RefreshSeconds { get; set; }
    public QrConfirm? Confirm { get; set; }
    public QrResult? Result { get; set; }
    public string? Error { get; set; }
    public List<ActivityItem> RecentActivities { get; set; } = new();
}

// "Öğrenci İşleri birimine giriş yapmak üzeresin" kartı; Token onay düğmesiyle birlikte geri gönderilir
public class QrConfirm
{
    public bool IsCheckIn { get; set; }
    public string UnitName { get; set; } = "";
    public string Token { get; set; } = "";
    public string TimeText { get; set; } = "";
}

// Kayıttan sonra gösterilen kart: "Giriş kaydedildi · 09:04 · Öğrenci İşleri Birimi"
public class QrResult
{
    public bool IsCheckIn { get; set; }
    public string TimeText { get; set; } = "";
    public string UnitName { get; set; } = "";
    public bool IsLate { get; set; }
    public bool HasLessonConflict { get; set; }
}

// Personel QR Ekranı'nın göstereceği veriler
public class StaffQrViewModel
{
    public List<Unit> Units { get; set; } = new();
    public int SelectedUnitId { get; set; }
    public bool IsOpen { get; set; }            // çalışma günü ve saati mi; değilse kod üretilmez
    public string ClosedText { get; set; } = "";
    public string QrSvg { get; set; } = "";
    public int SecondsLeft { get; set; }
    public int WindowSeconds { get; set; }
    public string? ScanLink { get; set; }   // sadece geliştirme ortamında dolu: QR'ın altında test için yazı olarak gösterilir
    public List<QrScanItem> RecentScans { get; set; } = new();
}

// "Son okutmalar" listesindeki satır
public class QrScanItem
{
    public string StudentName { get; set; } = "";
    public string TimeText { get; set; } = "";
    public string Label { get; set; } = "";    // "Giriş", "Geç giriş" ya da "Çıkış"
    public string ChipClass { get; set; } = "";
}
