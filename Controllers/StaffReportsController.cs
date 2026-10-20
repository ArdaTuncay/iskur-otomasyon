using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Personel Raporlar sayfası (/Staff/Reports): bu ayın başından bugüne sayılar, aylık puantaj, doluluk.
// Ayarlar'daki arşivden "Kayıtları görüntüle" ile açılırsa (?termId=3) aynı hesaplar o dönemin tarihleriyle yapılır.
// "Excel olarak indir" puantajı CSV olarak verir; "PDF olarak indir" tarayıcının yazdır penceresini açar (reports.js).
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
        var model = await new ReportLoader(_db).LoadAsync(term);
        var columns = new[] { "Öğrenci", "Çalışılan gün", "Toplam saat", "Geç giriş", "Devamsızlık" };
        var rows = model.Rows.Select(r => new[] { r.Name, r.WorkedDays.ToString(), r.Hours.ToString("0.#"), r.LateCount.ToString(), r.Absences.ToString("0.#") });
        var bytes = CsvText.ToBytes(columns, rows);
        var today = DateTime.Now;
        var fileName = term == null ? $"raporlar-{today:yyyy}-{today:MM}.csv" : $"raporlar-donem-{term.StartDate:yyyy-MM}.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    // ?termId= verildiyse o dönem, verilmediyse null (bu ay)
    private async Task<Term?> FindTermAsync(int? termId)
    {
        if (termId == null) return null;
        return await _db.Terms.FirstOrDefaultAsync(t => t.Id == termId);
    }
}
