namespace IskurOtomasyon.Models;

// Birimler ve Kontenjan sayfasının göstereceği veriler: controller doldurur, view sadece gösterir. Tablo değildir.
public class StaffUnitsViewModel
{
    public List<UnitRow> Units { get; set; } = new();
    public int StudentTotal => Units.Sum(u => u.StudentCount);
    public int QuotaTotal => Units.Sum(u => u.DailyQuota);

    public int MinQuota { get; set; }
    public int MaxQuota { get; set; }

    // "Genel kurallar" kartı (Settings'ten)
    public string WeeklyDays { get; set; } = "";   // "1 – 3"
    public string WorkHours { get; set; } = "";    // "09:00–16:00"

    public bool Saved { get; set; }
    public string? Error { get; set; }
}

public class UnitRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int StudentCount { get; set; }
    public int DailyQuota { get; set; }
}
