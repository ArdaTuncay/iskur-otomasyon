using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Bölüm başkanının öğrenciye danışman atadığı form (/Staff/Students/{id}/Advisor). Tasarımda yok, öğrenci formunun
// düzeniyle yapıldı (kullanıcı onayıyla). Yeni atamada eski atama bugün kapanır, yenisi bugün başlar; satırlar silinmez,
// böylece danışman geçmişi korunur. Öğrenci bölüm başkanının kapsamında değilse (başka bölüm) 404.
[Authorize(Roles = "DepartmentHead")]
[Route("Staff/Students/{id:int}/Advisor")]
public class StaffAdvisorController : Controller
{
    private readonly AppDbContext _db;

    public StaffAdvisorController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int id)
    {
        var student = await FindVisibleStudentAsync(id);
        if (student == null) return NotFound();

        var current = await CurrentAssignmentAsync(id);
        return View("Form", await FillAsync(new AdvisorFormViewModel { AdvisorUserId = current?.AdvisorUserId ?? 0 }, student));
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(int id, AdvisorFormViewModel form)
    {
        var student = await FindVisibleStudentAsync(id);
        if (student == null) return NotFound();

        var advisor = await _db.Users.FirstOrDefaultAsync(u => u.Id == form.AdvisorUserId);
        var current = await CurrentAssignmentAsync(id);
        if (advisor == null || !AdvisorRules.CanAdvise(advisor, student.DepartmentId)) form.Error = "Bölümünüzden bir danışman seçin.";
        else if (current?.AdvisorUserId == advisor.Id) form.Error = "Bu kişi zaten öğrencinin danışmanı.";
        if (form.Error != null) return View("Form", await FillAsync(form, student));

        // Önce eski atama kapanır, sonra yenisi açılır: "öğrencinin tek güncel danışmanı" indeksi ikisini aynı anda açık görmesin
        var today = DateOnly.FromDateTime(DateTime.Now);
        await using var transaction = await _db.Database.BeginTransactionAsync();
        if (current != null)
        {
            current.EndDate = today;
            await _db.SaveChangesAsync();
        }
        _db.AdvisorAssignments.Add(new AdvisorAssignment
        {
            StudentId = id, AdvisorUserId = advisor!.Id, StartDate = today, AssignedByUserId = CurrentUser.Id(User)
        });
        var previous = current == null ? "" : $" (önceki: {current.AdvisorUser.FullName})";
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = CurrentUser.Id(User), StudentId = id, Action = "Danışman atandı",
            Detail = $"{TurkishText.Genitive(student.User.FullName)} danışmanı {advisor.FullName} oldu{previous}"
        });
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["StudentSaved"] = "Danışman kaydedildi.";
        return RedirectToAction("Index", "StaffStudents", new { id });
    }

    // Öğrenci yalnız bölüm başkanının kapsamındaysa bulunur (StudentScope: kendi bölümü)
    private async Task<Student?> FindVisibleStudentAsync(int id)
    {
        var visible = await StudentScope.ForAsync(_db, User);
        return await visible.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
    }

    private Task<AdvisorAssignment?> CurrentAssignmentAsync(int studentId)
    {
        return _db.AdvisorAssignments.Include(a => a.AdvisorUser).FirstOrDefaultAsync(a => a.StudentId == studentId && a.EndDate == null);
    }

    // Seçenekler: öğrencinin bölümündeki danışmanlar ve bölüm başkanı, Türkçe alfabe sırasıyla
    private async Task<AdvisorFormViewModel> FillAsync(AdvisorFormViewModel form, Student student)
    {
        var candidates = await _db.Users
            .Where(u => (u.Role == UserRole.Advisor || u.Role == UserRole.DepartmentHead) && u.DepartmentId == student.DepartmentId)
            .ToListAsync();
        form.Options = candidates.OrderBy(u => u.FullName, TurkishText.Comparer).ToList();
        form.StudentId = student.Id;
        form.StudentName = student.User.FullName;
        form.Advisors = await AdvisorHistory.LoadAsync(_db, student.Id);
        return form;
    }
}
