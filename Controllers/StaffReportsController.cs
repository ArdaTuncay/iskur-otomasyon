using System.Text;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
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

    // Puantaj CSV olarak (bu ay ya da arşivdeki dönem). Ek paket yok: metin elle yazılır.
    // Noktalı virgül: Türkçe Excel'in ayırıcısı. BOM: Excel'in dosyayı UTF-8 okuyup Türkçe harfleri bozmaması için.
    [HttpGet("Csv")]
    public async Task<IActionResult> Csv(int? termId)
    {
        var term = await FindTermAsync(termId);
        if (termId != null && term == null) return NotFound();
        var model = await new ReportLoader(_db).LoadAsync(term);
        var csv = new StringBuilder();
        csv.AppendLine("Öğrenci;Çalışılan gün;Toplam saat;Geç giriş;Devamsızlık");
        foreach (var row in model.Rows)
        {
            csv.AppendLine($"{Cell(row.Name)};{row.WorkedDays};{row.Hours:0.#};{row.LateCount};{row.Absences:0.#}");
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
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

    // Bir metin hücresi. =, +, - ya da @ ile başlarsa Excel onu formül sanıp çalıştırabilir:
    // başına tek tırnak konur (formül enjeksiyonu). Ayırıcı ya da tırnak içeren metin tırnak içine alınır.
    private static string Cell(string text)
    {
        if (text.StartsWith('=') || text.StartsWith('+') || text.StartsWith('-') || text.StartsWith('@'))
        {
            text = "'" + text;
        }
        if (text.Contains(';') || text.Contains('"') || text.Contains('\n'))
        {
            text = "\"" + text.Replace("\"", "\"\"") + "\"";
        }
        return text;
    }
}
