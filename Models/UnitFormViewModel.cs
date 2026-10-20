namespace IskurOtomasyon.Models;

// Fakülte Yönetimi'nin öğrenciye birim atama formu: öğrenci, güncel birimi ve birim listesi. Tablo değildir.
public class UnitFormViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public string CurrentUnit { get; set; } = "";   // "Atanmadı" ya da birimin adı
    public int UnitId { get; set; }                 // formda seçilen; birimi varsa o seçili gelir

    public List<Unit> Units { get; set; } = new();
    public List<HistoryRow> History { get; set; } = new();   // birim geçmişi, en yeni önce
    public string? Error { get; set; }
}
