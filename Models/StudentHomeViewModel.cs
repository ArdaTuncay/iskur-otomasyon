namespace IskurOtomasyon.Models;

// Öğrenci Ana Sayfa'nın göstereceği veriler: controller doldurur, view sadece gösterir. Tablo değildir.
public class StudentHomeViewModel
{
    public string FirstName { get; set; } = "";
    public string Initials { get; set; } = "";
    public string DepartmentName { get; set; } = "";
    public string? UnitName { get; set; }   // birimi atanmamışsa boş
    public string? TodayUnitName { get; set; }   // bugünkü plan gününün birimi (plan anındaki birim)

    // Bugün kartı
    public DateOnly Today { get; set; }
    public bool IsWorkDayToday { get; set; }
    public CheckStatus TodayStatus { get; set; }
    public string WorkHours { get; set; } = "";   // bugünkü vardiyanın saatleri ("09:00 – 12:30")

    // Bu haftanın çalışma günleri (Pazartesi–Cuma); yarım gün 0,5 sayılır
    public List<WeekDayItem> WeekDays { get; set; } = new();
    public decimal SelectedDays { get; set; }
    public int MaxDays { get; set; }
    public decimal RemainingDays => Math.Max(0, MaxDays - SelectedDays);

    public decimal WorkedHoursThisMonth { get; set; }
    public List<ActivityItem> RecentActivities { get; set; } = new();
}

// Öğrencinin bugünkü QR durumu
public enum CheckStatus
{
    NotCheckedIn,
    CheckedIn,
    CheckedOut
}

// Haftalık şeritteki bir günün durumu
public enum WeekDayStatus
{
    Busy,       // Dersi çalışma saatiyle çakışıyor
    Approved,   // Onaylı planın günü
    Pending,    // Plan onay bekliyor
    Open        // Seçilebilir
}

public class WeekDayItem
{
    public DateOnly Date { get; set; }
    public WeekDayStatus Status { get; set; }
    public bool IsHalfDay { get; set; }   // plan günü yarım gün (öğleden önce / sonra)
}

// Son hareketler listesindeki bir satır: "Giriş" ya da "Çıkış" ve yerel saati
public class ActivityItem
{
    public string Type { get; set; } = "";
    public DateTime Time { get; set; }
}
