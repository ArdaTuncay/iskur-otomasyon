namespace IskurOtomasyon.Models;

// Devamsızlık bildirimi sayfaları: danışmanın bildirim formu ve Bildirimler listesi. Tablo değildir.
public class AbsenceReportFormViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public string Absences { get; set; } = "";       // "2 / 5 gün": formu doldururken yol göstersin
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? Description { get; set; }
    public string? Error { get; set; }
}

public class NotificationsViewModel
{
    public string Intro { get; set; } = "";          // role göre açıklama
    public List<AbsenceReportRow> Open { get; set; } = new();
    public List<AbsenceReportRow> History { get; set; } = new();
    public string? Saved { get; set; }
    public string? Error { get; set; }
}

public class AbsenceReportRow
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public string Department { get; set; } = "";
    public string Dates { get; set; } = "";           // "12 – 16 Ekim"
    public string Description { get; set; } = "";
    public List<string> Trail { get; set; } = new();  // "Bildirdi: Ayşe Danışman · 20 Ekim 14:05", "Dekanlığa iletti: ..."
    public string Status { get; set; } = "";
    public string ChipClass { get; set; } = "";
    public bool CanForward { get; set; }
    public bool CanClose { get; set; }
}
