namespace IskurOtomasyon.Models;

// Fakülte Yönetimi'nin katılım durumu formu: öğrencinin dönemleri, programdan çıkarma ve yeniden başlatma alanları. Tablo değildir.
public class ProgramFormViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public bool IsActive { get; set; }
    public List<HistoryRow> Periods { get; set; } = new();   // aynı satır görünümü: tarih aralığı + açıklama

    // Programdan çıkarma (öğrenci aktifken)
    public DateOnly? EndDate { get; set; }
    public ProgramEndKind? EndKind { get; set; }
    public string? EndReason { get; set; }

    // Yeniden başlatma (öğrenci pasifken)
    public DateOnly? StartDate { get; set; }

    public string? Error { get; set; }
}
