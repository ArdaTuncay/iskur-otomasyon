using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Filtreli raporlar (/Staff/Reports/Lists). Tasarımda yok (gereksinim §7): rapor seçici, yıl/ay/bölüm/danışman/öğrenci/
// program durumu filtreleri, tablo ve aynı filtrelerle CSV. Her rol kendi kapsamını görür (StudentScope); ay sonu dökümü ve
// ödeme listesi yalnız Fakülte Yönetimi'nde. Tasarımdaki Raporlar sayfası (aylık özet) StaffReportsController'da olduğu gibi kalır.
[Authorize(Roles = "Staff,DepartmentHead,Advisor")]
[Route("Staff/Reports/Lists")]
public class StaffReportListsController : Controller
{
    private readonly AppDbContext _db;

    public StaffReportListsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(ReportFilter filter)
    {
        var (title, table) = await BuildAsync(filter, fullPersonalData: false);
        var model = new ReportListViewModel
        {
            Filter = filter, Title = title, Table = table,
            Reports = ReportCatalog.For(User.IsInRole("Staff")),
            CanFilterDepartment = User.IsInRole("Staff"),
            Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync(),
            Advisors = await AdvisorHistory.CurrentAdvisorsAsync(_db, await StudentScope.ForAsync(_db, User))
        };
        return View(model);
    }

    [HttpGet("Csv")]
    public async Task<IActionResult> Csv(ReportFilter filter)
    {
        var (_, table, fileName) = await ExportAsync(filter, "CSV");
        return File(CsvText.ToBytes(table.Columns, table.Rows), "text/csv; charset=utf-8", fileName + ".csv");
    }

    // Aynı tablo Excel dosyası olarak (5 Kasım, kullanıcı isteği; XlsxFile)
    [HttpGet("Xlsx")]
    public async Task<IActionResult> Xlsx(ReportFilter filter)
    {
        var (title, table, fileName) = await ExportAsync(filter, "Excel");
        return File(XlsxFile.ToBytes(title, table.Columns, table.Rows), XlsxFile.ContentType, fileName + ".xlsx");
    }

    // Ekrandakiyle aynı filtre ve rapor. Ay sonu dökümünde T.C. ve IBAN, ödeme listesinde IBAN tam yazılır; dışa aktarma işlem kaydına girer.
    private async Task<(string Title, ReportTable Table, string FileName)> ExportAsync(ReportFilter filter, string format)
    {
        var (title, table) = await BuildAsync(filter, fullPersonalData: true);
        if (ReportCatalog.HasPersonalData(filter.Report))
        {
            var fields = filter.Report == ReportCatalog.Payment ? "IBAN tam" : "T.C. ve IBAN tam";   // ödeme listesinde T.C. yok
            Audit.Add(_db, CurrentUser.Id(User), "Kişisel veri dışa aktarıldı", $"{title} {format} olarak indirildi ({filter.Month:00}/{filter.Year}, {table.Rows.Count} öğrenci; {fields})");
            await _db.SaveChangesAsync();
        }
        var fileName = $"{filter.Report}-{filter.Year}{(filter.Month == null ? "" : "-" + filter.Month.Value.ToString("00"))}";
        return (title, table, fileName);
    }

    // Filtreyi düzeltir (yıl yoksa bu yıl, ay 1–12, yetkisiz rapor ilk rapora döner), veriyi okur ve raporu üretir
    private async Task<(string Title, ReportTable Table)> BuildAsync(ReportFilter filter, bool fullPersonalData)
    {
        var isStaff = User.IsInRole("Staff");
        var report = ReportCatalog.Find(filter.Report, isStaff);
        filter.Report = report.Key;
        var now = DateTime.Now;
        if (filter.Year < 2000 || filter.Year > 2100)   // sayfa ilk açıldığında: bu yılın bu ayı
        {
            filter.Year = now.Year;
            filter.Month ??= now.Month;
        }
        if (filter.Month < 1 || filter.Month > 12) filter.Month = null;
        if (filter.Status < 1 || filter.Status > 4) filter.Status = null;            // listede olmayan değer "hepsi" sayılır
        if (filter.Weekday < 1 || filter.Weekday > 5) filter.Weekday = null;
        if (filter.Attendance < 1 || filter.Attendance > 3) filter.Attendance = null;
        if (filter.Leave < 1 || filter.Leave > 3) filter.Leave = null;
        if (filter.Warning < 1 || filter.Warning > 2) filter.Warning = null;
        if (!isStaff) filter.DepartmentId = null;   // bölüm başkanı ve danışman zaten kendi kapsamında
        if (report.Key == "student-yearly") filter.Month = null;
        if (ReportCatalog.HasPersonalData(report.Key)) filter.Month ??= now.Month;   // döküm ve ödeme listesi aylıktır

        var data = await ReportData.LoadAsync(_db, await StudentScope.ForAsync(_db, User), filter);
        var table = report.Key switch
        {
            "student-monthly" => WorkReports.StudentMonthly(data),
            "department-monthly" => WorkReports.DepartmentMonthly(data),
            "faculty-monthly" => WorkReports.FacultyMonthly(data),
            "student-yearly" => WorkReports.StudentYearly(data),
            "planned-actual" => WorkReports.PlannedActual(data),
            "total-hours" => WorkReports.TotalHours(data),
            "leave-absence" => await StatusReports.LeaveAbsenceAsync(_db, data),
            "advisor-tasks" => await StatusReports.AdvisorTasksAsync(_db, data),
            "active-passive" => await StatusReports.ActivePassiveAsync(_db, data),
            "leave-near" => await StatusReports.LeaveNearAsync(_db, data),
            "dismissal" => await StatusReports.DismissalAsync(_db, data),
            ReportCatalog.Payment => WorkReports.Payment(data, fullPersonalData),
            _ => WorkReports.MonthEnd(data, fullPersonalData)
        };
        return (report.Title, table);
    }
}
