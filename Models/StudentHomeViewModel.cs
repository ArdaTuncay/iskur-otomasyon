namespace IskurOtomasyon.Models;

// Öğrenci Ana Sayfa'nın göstereceği veriler: controller doldurur, view sadece gösterir. Tablo değildir.
public class StudentHomeViewModel
{
    public string FirstName { get; set; } = "";
    public string Initials { get; set; } = "";
    public string DepartmentName { get; set; } = "";
    public string? UnitName { get; set; }   // birimi atanmamışsa boş

    // Bugün kartı
    public DateOnly Today { get; set; }
    public bool IsWorkDayToday { get; set; }
    public CheckStatus TodayStatus { get; set; }
    public string WorkHours { get; set; } = "";

    // Bu haftanın çalışma günleri (Pazartesi–Cuma)
    public List<WeekDayItem> WeekDays { get; set; } = new();
    public int SelectedDays { get; set; }
    public int MaxDays { get; set; }
    public int RemainingDays => Math.Max(0, MaxDays - SelectedDays);

    public int WorkedHoursThisMonth { get; set; }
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
    Approved,   // Onaylı çalışma günü
    Pending,    // Seçildi, onay bekliyor
    Open        // Seçilebilir
}

public class WeekDayItem
{
    public DateOnly Date { get; set; }
    public WeekDayStatus Status { get; set; }
}

// Son hareketler listesindeki bir satır: "Giriş" ya da "Çıkış" ve yerel saati
public class ActivityItem
{
    public string Type { get; set; } = "";
    public DateTime Time { get; set; }
}
