namespace IskurOtomasyon.Models;

// Öğrencinin Ders Programı sayfası: Pazartesi–Cuma her gün bir kart. Controller doldurur, view gösterir. Tablo değildir.
public class StudentScheduleViewModel
{
    public string TermName { get; set; } = "";
    public string Department { get; set; } = "";
    public string WorkHours { get; set; } = "";     // "09:00–16:00"
    public List<ScheduleDay> Days { get; set; } = new();

    // "Ders programını yükle" sonucu (biri dolu olur ya da ikisi de boş)
    public string? UploadMessage { get; set; }
    public string? UploadError { get; set; }
}

public class ScheduleDay
{
    public string DayName { get; set; } = "";       // "Pazartesi"
    public bool IsBusy { get; set; }                // dersi çalışma saatiyle çakışıyor ("Yoğun gün")
    public string HoursText { get; set; } = "";     // "7 saat" ya da "Ders yok"
    public List<ScheduleLesson> Lessons { get; set; } = new();
}

public class ScheduleLesson
{
    public string TimeText { get; set; } = "";      // "09:00–11:00"
    public string Title { get; set; } = "";
}
