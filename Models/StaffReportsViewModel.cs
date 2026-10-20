namespace IskurOtomasyon.Models;

// Personel Raporlar sayfasının verisi: içinde bulunulan ayın başından bugüne ya da arşivdeki bir dönem. Tablo değildir.
public class StaffReportsViewModel
{
    public int? TermId { get; set; }                 // arşivden açıldıysa dönem; null ise bu ay
    public bool IsTerm => TermId != null;
    public string PeriodText { get; set; } = "";     // "Ekim 2026 · 1 – 8 Ekim · Tüm birimler"
    public decimal TotalHours { get; set; }
    public int WorkingStudents { get; set; }
    public int LateCount { get; set; }
    public decimal AbsenceCount { get; set; }

    public List<ReportRow> Rows { get; set; } = new();     // ada göre sıralı, tamamı (CSV hepsini yazar)
    public int QuotaTotal { get; set; }                    // tüm birimlerin günlük kontenjan toplamı
    public List<OccupancyDay> Week { get; set; } = new();  // bu haftanın Pzt–Cum doluluğu
    public List<TopUnit> TopUnits { get; set; } = new();
}

// "Aylık puantaj" satırı
public class ReportRow
{
    public string Name { get; set; } = "";
    public int WorkedDays { get; set; }
    public decimal Hours { get; set; }
    public int LateCount { get; set; }
    public decimal Absences { get; set; }
}

// "Gün bazlı doluluk" çubuğu
public class OccupancyDay
{
    public string DayName { get; set; } = "";   // "Pzt"
    public int Used { get; set; }               // bekleyen + onaylı seçim sayısı
}

// "En çok öğrenci çalışan birimler" satırı
public class TopUnit
{
    public string Name { get; set; } = "";
    public int StudentCount { get; set; }
    public int WidthPercent { get; set; }       // en kalabalık birime göre çubuk genişliği
}
