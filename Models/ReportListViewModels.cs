namespace IskurOtomasyon.Models;

// Filtreli raporlar sayfası (/Staff/Reports/Lists). Filtreler ekrana ve CSV'ye aynı uygulanır. Tablo değildir.
public class ReportFilter
{
    public string Report { get; set; } = "";       // rapor anahtarı (ReportCatalog)
    public int Year { get; set; }
    public int? Month { get; set; }                // boşsa bütün yıl
    public int? DepartmentId { get; set; }
    public int? AdvisorId { get; set; }
    public string? Student { get; set; }           // ad ya da numara
    public int? Status { get; set; }               // 1 aktif, 2 pasif (program durumu)
    public int? Task { get; set; }                 // sadece görev raporu: 1 tamamlanmayan, 2 tamamlanan

    // Metot (özellik değil): model doğrulaması özellikleri okur, yıl henüz boşken (0) tarih kurulamaz
    public DateOnly From() => new(Year, Month ?? 1, 1);
    public DateOnly To() => Month == null ? new DateOnly(Year, 12, 31) : From().AddMonths(1).AddDays(-1);
}

// Her rapor aynı biçimde döner: başlıklar ve satırlar (ekranda tablo, CSV'de satır)
public class ReportTable
{
    public string[] Columns { get; set; } = Array.Empty<string>();
    public List<string[]> Rows { get; set; } = new();
    public string? Note { get; set; }               // tablonun altındaki kısa açıklama
}

public class ReportListViewModel
{
    public ReportFilter Filter { get; set; } = new();
    public List<(string Key, string Title)> Reports { get; set; } = new();
    public List<Department> Departments { get; set; } = new();
    public List<User> Advisors { get; set; } = new();
    public bool CanFilterDepartment { get; set; }   // yalnız Fakülte Yönetimi bölüm seçer
    public string Title { get; set; } = "";
    public ReportTable Table { get; set; } = new();
}
