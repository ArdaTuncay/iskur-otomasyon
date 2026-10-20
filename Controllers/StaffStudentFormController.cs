using System.Security.Claims;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Personelin öğrenci eklediği ve bilgilerini düzenlediği form (/Staff/Students/New, /Staff/Students/{id}/Edit).
// Tasarımda yok, kullanıcı onayıyla eklendi. Yeni öğrencinin ilk şifresi rastgele üretilir ve personele bir kez gösterilir.
[Authorize(Roles = "Staff")]
[Route("Staff/Students")]
public class StaffStudentFormController : Controller
{
    private readonly AppDbContext _db;

    public StaffStudentFormController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("New")]
    public async Task<IActionResult> New()
    {
        return View("Form", await FillListsAsync(new StudentFormViewModel()));
    }

    // NoStore: geçici şifrenin göründüğü cevap tarayıcı geçmişinde/önbellekte saklanmasın
    [HttpPost("New")]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> New(StudentFormViewModel form)
    {
        form.StudentId = null;
        form.Error = await ValidateAsync(form, null);
        if (form.Error != null) return View("Form", await FillListsAsync(form));

        var password = TemporaryPassword.Create();
        var user = new User { Role = UserRole.Student, LoginNo = form.LoginNo!.Trim(), FullName = form.FullName!.Trim(), Email = CleanEmail(form.Email) };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        var student = new Student { User = user, DepartmentId = form.DepartmentId, EducationType = form.EducationType, UnitId = form.UnitId };
        _db.Students.Add(student);
        _db.ProgramPeriods.Add(new ProgramPeriod { Student = student, StartDate = DateOnly.FromDateTime(DateTime.Now) });   // bugün başlar: aktif
        Log("Öğrenci eklendi", $"{user.FullName} öğrenci olarak eklendi ({user.LoginNo})");
        await _db.SaveChangesAsync();   // öğrenci, kullanıcı ve işlem kaydı birlikte kaydedilir

        // Yönlendirme yapılmaz: şifre sadece bu cevapta görünür, TempData'ya ya da veritabanına düz yazılmaz
        return View("Created", new StudentCreatedViewModel
        {
            StudentId = student.Id,
            FullName = user.FullName,
            LoginNo = user.LoginNo,
            TemporaryPassword = password
        });
    }

    [HttpGet("{id:int}/Edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var student = await _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (student == null) return NotFound();

        var form = new StudentFormViewModel
        {
            StudentId = id,
            FullName = student.User.FullName,
            LoginNo = student.User.LoginNo,
            Email = student.User.Email,
            DepartmentId = student.DepartmentId,
            EducationType = student.EducationType,
            UnitId = student.UnitId
        };
        return View("Form", await FillListsAsync(form));
    }

    // Birim değişirse yeni seçimler yeni birime yazılır; mevcut seçimler ve girişler eski biriminde kalır
    [HttpPost("{id:int}/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StudentFormViewModel form)
    {
        var student = await _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (student == null) return NotFound();

        form.StudentId = id;
        form.Error = await ValidateAsync(form, student.UserId);
        if (form.Error != null) return View("Form", await FillListsAsync(form));

        student.User.FullName = form.FullName!.Trim();
        student.User.LoginNo = form.LoginNo!.Trim();
        student.User.Email = CleanEmail(form.Email);
        student.DepartmentId = form.DepartmentId;
        student.EducationType = form.EducationType;
        student.UnitId = form.UnitId;
        Log("Öğrenci güncellendi", $"{TurkishText.Genitive(student.User.FullName)} bilgileri güncellendi");
        await _db.SaveChangesAsync();

        TempData["StudentSaved"] = "Öğrenci bilgileri kaydedildi.";   // yönlendirmeden sonra bir kez okunan mesaj
        return RedirectToAction("Index", "StaffStudents", new { id });
    }

    // Biçim kuralları StudentFormRules'ta; numara başka bir öğrencide var mı ve bölüm/birim gerçekten var mı burada
    private async Task<string?> ValidateAsync(StudentFormViewModel form, int? ownUserId)
    {
        var error = StudentFormRules.Validate(form.FullName, form.LoginNo, form.Email, form.EducationType);
        if (error != null) return error;

        var loginNo = form.LoginNo!.Trim();
        if (await _db.Users.AnyAsync(u => u.Role == UserRole.Student && u.LoginNo == loginNo && u.Id != ownUserId))
        {
            return "Bu numarayla kayıtlı başka bir öğrenci var.";
        }
        if (!await _db.Departments.AnyAsync(d => d.Id == form.DepartmentId)) return "Bölümü seçin.";
        if (!await _db.Units.AnyAsync(u => u.Id == form.UnitId)) return "Birimi seçin.";
        return null;
    }

    // Açılır listeler: bölümler kayıt sırasıyla, birimler Türkçe alfabe sırasıyla (Öğrenciler sayfasındaki gibi)
    private async Task<StudentFormViewModel> FillListsAsync(StudentFormViewModel form)
    {
        var turkish = StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), ignoreCase: false);
        form.Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync();
        form.Units = (await _db.Units.ToListAsync()).OrderBy(u => u.Name, turkish).ToList();
        return form;
    }

    private static string? CleanEmail(string? email)
    {
        return string.IsNullOrWhiteSpace(email) ? null : email.Trim();
    }

    private void Log(string action, string detail)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        _db.AuditLogs.Add(new AuditLog { UserId = userId, Action = action, Detail = detail });
    }
}
