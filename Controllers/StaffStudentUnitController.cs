using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Fakülte Yönetimi'nin öğrenciye birim atadığı form (/Staff/Students/{id}/Unit). Tasarımda yok, danışman formunun
// düzeniyle yapıldı (kullanıcı onayıyla). Öğrenci birimsiz eklenir, birim buradan atanır ya da değiştirilir.
// Birim değişirse yeni seçimler yeni birime yazılır; mevcut seçimler ve girişler eski biriminde kalır.
[Authorize(Roles = "Staff")]
[Route("Staff/Students/{id:int}/Unit")]
public class StaffStudentUnitController : Controller
{
    private readonly AppDbContext _db;

    public StaffStudentUnitController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int id)
    {
        var student = await FindStudentAsync(id);
        if (student == null) return NotFound();

        return View("Form", await FillAsync(new UnitFormViewModel { UnitId = student.UnitId ?? 0 }, student));
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(int id, UnitFormViewModel form)
    {
        var student = await FindStudentAsync(id);
        if (student == null) return NotFound();

        var unit = await _db.Units.FirstOrDefaultAsync(u => u.Id == form.UnitId);
        if (unit == null) form.Error = "Birimi seçin.";
        else if (student.UnitId == unit.Id) form.Error = "Öğrenci zaten bu birimde.";
        if (form.Error != null) return View("Form", await FillAsync(form, student));

        var previous = student.Unit == null ? "" : $" (önceki: {student.Unit.Name})";
        student.UnitId = unit!.Id;
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = CurrentUser.Id(User), StudentId = id, Action = "Birim atandı",
            Detail = $"{TurkishText.Genitive(student.User.FullName)} birimi {unit.Name} oldu{previous}"
        });
        await _db.SaveChangesAsync();

        TempData["StudentSaved"] = "Birim kaydedildi.";
        return RedirectToAction("Index", "StaffStudents", new { id });
    }

    private Task<Student?> FindStudentAsync(int id)
    {
        return _db.Students.Include(s => s.User).Include(s => s.Unit).FirstOrDefaultAsync(s => s.Id == id);
    }

    // Birimler Türkçe alfabe sırasıyla (Öğrenciler sayfasındaki gibi)
    private async Task<UnitFormViewModel> FillAsync(UnitFormViewModel form, Student student)
    {
        form.Units = (await _db.Units.ToListAsync()).OrderBy(u => u.Name, TurkishText.Comparer).ToList();
        form.StudentId = student.Id;
        form.StudentName = student.User.FullName;
        form.CurrentUnit = student.Unit?.Name ?? "Atanmadı";
        return form;
    }
}
