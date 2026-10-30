namespace IskurOtomasyon.Models;

// Devam kayıtları sayfaları: Fakülte Yönetimi'nin düzeltme sayfası (/Staff/Students/{id}/Attendance) ve öğrencinin
// kendi listesi (/Student/Attendance). Tablo değildir.
public class AttendanceFormViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public List<AttendanceDayRow> Days { get; set; } = new();
    public List<CorrectionRow> Corrections { get; set; } = new();
    public bool Saved { get; set; }
    public bool CanCorrect { get; set; }                // yalnız Fakülte Yönetimi düzeltir; diğerleri okur
    public List<DateOnly> Months { get; set; } = new(); // ay seçici: onaylı planı olan aylar
    public DateOnly? Month { get; set; }                // seçilen ay; boşsa katılım dönemindeki son günler

    // Düzeltme formu: listeden seçilen plan günü ve yeni saatler
    public int? PlanDayId { get; set; }
    public string SelectedDay { get; set; } = "";      // "20 Ekim Salı · Tam gün"
    public TimeOnly? CheckIn { get; set; }
    public TimeOnly? CheckOut { get; set; }
    public string? Reason { get; set; }
    public string? Error { get; set; }
}

public class StudentAttendanceViewModel
{
    public List<DateOnly> Months { get; set; } = new(); // ay seçici: onaylı planı olan aylar (geçmiş yıllar dahil)
    public DateOnly? Month { get; set; }                // seçilen ay; boşsa bu katılım dönemi
    public string Absences { get; set; } = "";          // "1 / 5 gün" (dönem) ya da "1 gün" (seçilen ay)
    public string Planned { get; set; } = "";           // "5 gün · 35 saat" (onaylı plan günleri)
    public string Actual { get; set; } = "";            // "2 gün · 14 saat" (çıkışı yapılmış günler)
    public string? Warning { get; set; }                // yalnız katılım dönemi görünümünde
    public string WarningChip { get; set; } = "";
    public List<AttendanceDayRow> Days { get; set; } = new();

    public string PeriodLabel => Month == null ? "bu katılım dönemi" : Month.Value.ToString("MMMM yyyy");
}

// Onaylı bir plan günü ve devam durumu
public class AttendanceDayRow
{
    public int PlanDayId { get; set; }
    public string DateText { get; set; } = "";          // "20 Ekim Salı"
    public string Shift { get; set; } = "";             // "Tam gün" / "Öğleden önce" / "Öğleden sonra"
    public string CheckIn { get; set; } = "—";
    public string CheckOut { get; set; } = "—";
    public string Status { get; set; } = "";            // Tamamladı, Çıkış yok, Gelmedi, İzinli, Tatil, Bekleniyor
    public string ChipClass { get; set; } = "";
    public bool IsCorrected { get; set; }               // en az bir düzeltmesi var
}

// Düzeltme geçmişinde bir satır
public class CorrectionRow
{
    public string Title { get; set; } = "";             // "20 Ekim: giriş — → 09:05, çıkış — → 16:00"
    public string Meta { get; set; } = "";              // "Neden · Demo Personel · 20 Ekim 21:30"
}
