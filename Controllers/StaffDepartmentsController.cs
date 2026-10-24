using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Bölümler sayfası (/Staff/Departments): bölüm listesi, yeni bölüm ekleme ve bölüm adını düzeltme (gereksinim §2.1).
// Tasarımda yok; Kullanıcılar ve Birimler sayfalarının bileşenleriyle yapıldı. Silme yok, çünkü öğrenci ve personel bölüme bağlı.
[Authorize(Roles = "Staff")]
[Route("Staff/Departments")]
public class StaffDepartmentsController : Controller
{
    private readonly AppDbContext _db;

    public StaffDepartmentsController(AppDbContext db)
    {
        _db = db;
    }

    // add=true yeni bölüm formunu, edit=<id> o bölümün ad düzeltme formunu açar
    [HttpGet("")]
    public async Task<IActionResult> Index(bool add = false, int? edit = null)
    {
        var model = await BuildModelAsync();
        if (edit != null)
        {
            var row = model.Rows.FirstOrDefault(r => r.Id == edit);
            if (row == null) return NotFound();
            model.FormOpen = true;
            model.EditId = row.Id;
            model.FormName = row.Name;
        }
        else if (add)
        {
            model.FormOpen = true;
        }
        return View(model);
    }

    // Formun kaydı: id boşsa yeni bölüm, doluysa ad düzeltme. Hata varsa form açık ve girilen adla sayfa yeniden gösterilir.
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(int? id, string? name)
    {
        Department? department = null;
        if (id != null)
        {
            department = await _db.Departments.FindAsync(id.Value);
            if (department == null) return NotFound();
        }

        var cleanName = name?.Trim() ?? "";
        var otherNames = await _db.Departments.Where(d => d.Id != id).Select(d => d.Name).ToListAsync();
        var error = DepartmentRules.Validate(cleanName, otherNames);
        if (error != null)
        {
            var model = await BuildModelAsync();
            model.FormOpen = true;
            model.EditId = id;
            model.FormName = name;
            model.Error = error;
            return View("Index", model);
        }

        var staffId = CurrentUser.Id(User);
        if (department == null)
        {
            _db.Departments.Add(new Department { Name = cleanName });
            Audit.Add(_db, staffId, "Bölüm eklendi", $"{cleanName} bölümü eklendi");
            TempData["DepartmentSaved"] = $"{cleanName} bölümü eklendi";
        }
        else if (department.Name != cleanName)
        {
            Audit.Add(_db, staffId, "Bölüm adı değiştirildi", $"{department.Name} bölümünün adı {cleanName} olarak değiştirildi");
            department.Name = cleanName;
            TempData["DepartmentSaved"] = "Bölüm adı kaydedildi";
        }
        await _db.SaveChangesAsync();   // bölüm ve işlem kaydı birlikte kaydedilir
        return RedirectToAction("Index");
    }

    // Bölümler, bölüm başkanları ve aktif öğrenci sayıları; ada göre Türkçe alfabe sırasıyla
    private async Task<StaffDepartmentsViewModel> BuildModelAsync()
    {
        var departments = await _db.Departments.ToListAsync();
        var heads = await _db.Users.Where(u => u.Role == UserRole.DepartmentHead && u.DepartmentId != null).ToListAsync();
        var activeStudents = await _db.Students
            .Where(s => _db.ProgramPeriods.Any(p => p.StudentId == s.Id && p.EndDate == null))   // açık katılım dönemi = aktif
            .Select(s => s.DepartmentId)
            .ToListAsync();

        var model = new StaffDepartmentsViewModel { SavedMessage = TempData["DepartmentSaved"] as string };
        foreach (var department in departments.OrderBy(d => d.Name, TurkishText.Comparer))
        {
            model.Rows.Add(new DepartmentRow
            {
                Id = department.Id,
                Name = department.Name,
                Head = heads.FirstOrDefault(u => u.DepartmentId == department.Id)?.FullName ?? "—",
                ActiveStudents = activeStudents.Count(id => id == department.Id)
            });
        }
        return model;
    }
}
