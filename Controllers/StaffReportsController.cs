using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Personel Raporlar sayfası (/Staff/Reports): bu ayın başından bugüne sayılar, aylık puantaj, doluluk.
// Ayarlar'daki arşivden "Kayıtları görüntüle" ile açılırsa (?termId=3) aynı hesaplar o dönemin tarihleriyle yapılır.
// "Excel olarak indir" puantajı Excel dosyası, "CSV indir" CSV olarak verir (5 Kasım, kullanıcı isteği; önceden Excel düğmesi
// CSV veriyordu); "PDF olarak indir" tarayıcının yazdır penceresini açar (reports.js).
[Authorize(Roles = "Staff")]
[Route("Staff/Reports")]
public class StaffReportsController : Controller
{
    private readonly AppDbContext _db;

    public StaffReportsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int? termId)
    {
        var term = await FindTermAsync(termId);
        if (termId != null && term == null) return NotFound();
        return View(await new ReportLoader(_db).LoadAsync(term));
    }

    // Puantaj CSV olarak (bu ay ya da arşivdeki dönem). Ek paket yok: metin CsvText ile yazılır.
    [HttpGet("Csv")]
    public async Task<IActionResult> Csv(int? termId)
    {
        var term = await FindTermAsync(termId);
        if (termId != null && term == null) return NotFound();
        var (columns, rows) = await TimesheetAsync(term);
        return File(CsvText.ToBytes(columns, rows), "text/csv; charset=utf-8", FileName(term) + ".csv");
    }

    // Aynı puantaj Excel dosyası olarak (XlsxFile; sütun genişlikleri dosyada)
    [HttpGet("Xlsx")]
    public async Task<IActionResult> Xlsx(int? termId)
    {
        var term = await FindTermAsync(termId);
        if (termId != null && term == null) return NotFound();
        var (columns, rows) = await TimesheetAsync(term);
        return File(XlsxFile.ToBytes("Puantaj", columns, rows), XlsxFile.ContentType, FileName(term) + ".xlsx");
    }

    // Puantaj tablosu: başlıklar ve öğrenci başına bir satır
    private async Task<(string[] Columns, List<string[]> Rows)> TimesheetAsync(Term? term)
    {
        var model = await new ReportLoader(_db).LoadAsync(term);
        var columns = new[] { "Öğrenci", "Çalışılan gün", "Toplam saat", "Geç giriş", "Devamsızlık" };
        var rows = model.Rows.Select(r => new[] { r.Name, r.WorkedDays.ToString(), r.Hours.ToString("0.#"), r.LateCount.ToString(), r.Absences.ToString("0.#") }).ToList();
        return (columns, rows);
    }

    private static string FileName(Term? term)
    {
        var today = DateTime.Now;
        return term == null ? $"raporlar-{today:yyyy}-{today:MM}" : $"raporlar-donem-{term.StartDate:yyyy-MM}";
    }

    // ?termId= verildiyse o dönem, verilmediyse null (bu ay)
    private async Task<Term?> FindTermAsync(int? termId)
    {
        if (termId == null) return null;
        return await _db.Terms.FirstOrDefaultAsync(t => t.Id == termId);
    }
}
