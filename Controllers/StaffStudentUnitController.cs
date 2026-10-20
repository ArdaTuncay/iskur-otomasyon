using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Fakülte Yönetimi'nin öğrenciye birim atadığı form (/Staff/Students/{id}/Unit). Tasarımda yok, danışman formunun
// düzeniyle yapıldı (kullanıcı onayıyla). Öğrenci birimsiz eklenir, birim buradan atanır ya da değiştirilir.
// Birim geçmişi tutulur (UnitAssignments): eski atama bugün kapanır, yenisi bugün başlar. Birim değişirse yeni planlar yeni
// birime yazılır; gönderilmiş planların günleri ve girişler plan anındaki birimde kalır.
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

        var current = await CurrentAssignmentAsync(id);
        return View("Form", await FillAsync(new UnitFormViewModel { UnitId = current?.UnitId ?? 0 }, student));
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(int id, UnitFormViewModel form)
    {
        var student = await FindStudentAsync(id);
        if (student == null) return NotFound();

        var unit = await _db.Units.FirstOrDefaultAsync(u => u.Id == form.UnitId);
        var current = await CurrentAssignmentAsync(id);
        if (unit == null) form.Error = "Birimi seçin.";
        else if (current?.UnitId == unit.Id) form.Error = "Öğrenci zaten bu birimde.";
        if (form.Error != null) return View("Form", await FillAsync(form, student));

        // Önce eski atama kapanır, sonra yenisi açılır: "tek güncel birim" indeksi ikisini aynı anda açık görmesin
        var today = DateOnly.FromDateTime(DateTime.Now);
        await using var transaction = await _db.Database.BeginTransactionAsync();
        if (current != null)
        {
            current.EndDate = today;
            await _db.SaveChangesAsync();
        }
        _db.UnitAssignments.Add(new UnitAssignment { StudentId = id, UnitId = unit!.Id, StartDate = today, AssignedByUserId = CurrentUser.Id(User) });
        var previous = current == null ? "" : $" (önceki: {current.Unit.Name})";
        Audit.Add(_db, CurrentUser.Id(User), "Birim atandı", $"{TurkishText.Genitive(student.User.FullName)} birimi {unit.Name} oldu{previous}", student);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["StudentSaved"] = "Birim kaydedildi.";
        return RedirectToAction("Index", "StaffStudents", new { id });
    }

    private Task<Student?> FindStudentAsync(int id)
    {
        return _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
    }

    private Task<UnitAssignment?> CurrentAssignmentAsync(int studentId)
    {
        return _db.UnitAssignments.Include(a => a.Unit).FirstOrDefaultAsync(a => a.StudentId == studentId && a.EndDate == null);
    }

    // Birimler Türkçe alfabe sırasıyla (Öğrenciler sayfasındaki gibi)
    private async Task<UnitFormViewModel> FillAsync(UnitFormViewModel form, Student student)
    {
        form.Units = (await _db.Units.ToListAsync()).OrderBy(u => u.Name, TurkishText.Comparer).ToList();
        form.StudentId = student.Id;
        form.StudentName = student.User.FullName;
        var assignments = await _db.UnitAssignments.Include(a => a.Unit).Where(a => a.StudentId == student.Id)
            .OrderByDescending(a => a.StartDate).ThenByDescending(a => a.Id).ToListAsync();
        form.CurrentUnit = assignments.FirstOrDefault(a => a.EndDate == null)?.Unit.Name ?? "Atanmadı";
        foreach (var a in assignments)
        {
            var end = a.EndDate == null ? "devam ediyor" : a.EndDate.Value.ToString("d MMM yyyy");
            form.History.Add(new HistoryRow { Name = a.Unit.Name, Period = $"{a.StartDate:d MMM yyyy} – {end}", IsCurrent = a.EndDate == null });
        }
        return form;
    }
}
