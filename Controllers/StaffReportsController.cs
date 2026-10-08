using System.Text;
using IskurOtomasyon.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IskurOtomasyon.Controllers;

// Personel Raporlar sayfası (/Staff/Reports): bu ayın başından bugüne sayılar, aylık puantaj, doluluk.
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
    public async Task<IActionResult> Index()
    {
        var model = await new ReportLoader(_db).LoadAsync();
        return View(model);
    }

    // Aylık puantaj CSV olarak. Ek paket yok: metin elle yazılır.
    // Noktalı virgül: Türkçe Excel'in ayırıcısı. BOM: Excel'in dosyayı UTF-8 okuyup Türkçe harfleri bozmaması için.
    [HttpGet("Csv")]
    public async Task<IActionResult> Csv()
    {
        var model = await new ReportLoader(_db).LoadAsync();
        var csv = new StringBuilder();
        csv.AppendLine("Öğrenci;Çalışılan gün;Toplam saat;Geç giriş;Devamsızlık");
        foreach (var row in model.Rows)
        {
            csv.AppendLine($"{Cell(row.Name)};{row.WorkedDays};{row.Hours};{row.LateCount};{row.Absences}");
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
        var today = DateTime.Now;
        return File(bytes, "text/csv; charset=utf-8", $"raporlar-{today:yyyy}-{today:MM}.csv");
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
