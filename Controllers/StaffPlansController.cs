using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Personel Aylık planlar sayfası (/Staff/Plans). Tasarımda yok (kullanıcı isteği, 23 Ekim): seçilen ayda öğrencilerin plan
// günleri, öğrenci başına bir satır. Onay ve ret Onaylar'da; Fakülte Yönetimi satırdaki "Düzenle" ile planın ileri günlerini
// değiştirir (StaffPlanEditController), diğer roller salt okur. Her rol kendi kapsamını görür (StudentScope).
// Satırları PlanListLoader hazırlar; "CSV indir" ve "Excel indir" aynı filtrelerle aynı satırları dosyaya yazar (5 Kasım, kullanıcı isteği).
[Authorize(Roles = "Staff,DepartmentHead,Advisor")]
[Route("Staff/Plans")]
public class StaffPlansController : Controller
{
    private readonly AppDbContext _db;

    public StaffPlansController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int? year, int? month, int? departmentId, int? unitId, string? status, string? q)
    {
        return View(await LoadAsync(year, month, departmentId, unitId, status, q));
    }

    // Kişisel veri (T.C., IBAN) içermediği için işlem kaydına yazılmaz
    [HttpGet("Csv")]
    public async Task<IActionResult> Csv(int? year, int? month, int? departmentId, int? unitId, string? status, string? q)
    {
        var model = await LoadAsync(year, month, departmentId, unitId, status, q);
        var (columns, rows) = PlanExport.Build(model);
        var fileName = $"aylik-planlar-{model.Year}-{model.Month:00}.csv";
        return File(CsvText.ToBytes(columns, rows), "text/csv; charset=utf-8", fileName);
    }

    // Aynı tablo Excel dosyası olarak; sütun genişlikleri dosyada durur (XlsxFile)
    [HttpGet("Xlsx")]
    public async Task<IActionResult> Xlsx(int? year, int? month, int? departmentId, int? unitId, string? status, string? q)
    {
        var model = await LoadAsync(year, month, departmentId, unitId, status, q);
        var (columns, rows) = PlanExport.Build(model);
        var fileName = $"aylik-planlar-{model.Year}-{model.Month:00}.xlsx";
        return File(XlsxFile.ToBytes("Aylık planlar", columns, rows), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
    }

    // Filtreler adreste durur (tek GET formu). Ay ya da yıl yoksa veya geçersizse bu ay.
    private async Task<StaffPlansViewModel> LoadAsync(int? year, int? month, int? departmentId, int? unitId, string? status, string? q)
    {
        var now = DateTime.Now;
        if (year == null || year < 2000 || year > 2100) year = now.Year;
        if (month == null || month < 1 || month > 12) month = now.Month;
        var isStaff = User.IsInRole("Staff");

        var model = new StaffPlansViewModel
        {
            Year = year.Value,
            Month = month.Value,
            DepartmentId = isStaff ? departmentId : null,   // bölüm başkanı ve danışman zaten kendi kapsamında
            UnitId = unitId,
            Status = status,
            Query = q,
            CanFilterDepartment = isStaff,
            CanEditPlans = isStaff,   // planı değiştirme yalnız Fakülte Yönetimi'nde (StaffPlanEditController)
            Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync(),
            Units = (await _db.Units.ToListAsync()).OrderBy(u => u.Name, TurkishText.Comparer).ToList()
        };
        var visible = await StudentScope.ForAsync(_db, User);
        return await new PlanListLoader(_db).LoadAsync(visible, model);
    }
}
