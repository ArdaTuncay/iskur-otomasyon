using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Personel Aylık planlar sayfası (/Staff/Plans). Tasarımda yok (kullanıcı isteği, 23 Ekim): seçilen ayda öğrencilerin plan
// günleri, öğrenci başına bir satır. Onay ve ret Onaylar'da; Fakülte Yönetimi satırdaki "Düzenle" ile planın ileri günlerini
// değiştirir (StaffPlanEditController), diğer roller salt okur. Her rol kendi kapsamını görür (StudentScope).
// Satırları PlanListLoader hazırlar.
[Authorize(Roles = "Staff,DepartmentHead,Advisor")]
[Route("Staff/Plans")]
public class StaffPlansController : Controller
{
    private readonly AppDbContext _db;

    public StaffPlansController(AppDbContext db)
    {
        _db = db;
    }

    // Filtreler adreste durur (tek GET formu). Ay ya da yıl yoksa veya geçersizse bu ay.
    [HttpGet("")]
    public async Task<IActionResult> Index(int? year, int? month, int? departmentId, string? status, string? q)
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
            Status = status,
            Query = q,
            CanFilterDepartment = isStaff,
            CanEditPlans = isStaff,   // planı değiştirme yalnız Fakülte Yönetimi'nde (StaffPlanEditController)
            Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync()
        };
        var visible = await StudentScope.ForAsync(_db, User);
        return View(await new PlanListLoader(_db).LoadAsync(visible, model));
    }
}
