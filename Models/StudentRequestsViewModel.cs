using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Models;

// Öğrencinin İzin / Mazeret sayfası: form (yazılan değerler hata olunca kaybolmasın diye burada taşınır) ve "Taleplerim".
// Tablo değildir. Öğrenci kimliği formda yoktur, giriş yapan kullanıcıdan alınır.
public class StudentRequestsViewModel
{
    public RequestForm Form { get; set; } = new();
    public bool Sent { get; set; }
    public string? SentNote { get; set; }               // gönderilen talep haktan 0 gün düşüyorsa nedeni
    public string? Error { get; set; }
    public LeaveSummary Leave { get; set; } = new();   // izin hakkı: kullanılan, bekleyen, kalan, sağlık raporu
    public List<MyRequestRow> MyRequests { get; set; } = new();
}

// Formdan gelen alanlar. Mazerette sadece StartDate ("Tarih") kullanılır. Gerekçe zorunlu, açıklama isteğe bağlı.
public class RequestForm
{
    public RequestType Type { get; set; } = RequestType.Leave;
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? Reason { get; set; }
    public string? Description { get; set; }
}

// "Taleplerim" listesindeki bir satır
public class MyRequestRow
{
    public string TypeLabel { get; set; } = "";
    public string DateText { get; set; } = "";       // "27 – 28 Ekim · 1,5 gün"
    public string DecisionText { get; set; } = "";   // "Başvuru 20 Eki 2026 · Karar: Ayşe Demir, 21 Eki 2026"
    public string? DurationNote { get; set; }        // haktan 0 gün düşüyorsa nedeni
    public string StatusLabel { get; set; } = "";
    public string ChipClass { get; set; } = "";
}
