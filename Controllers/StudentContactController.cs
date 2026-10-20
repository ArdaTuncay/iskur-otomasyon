using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Profil > Bilgilerimi düzenle (/Student/Profile/Edit): öğrenci IBAN, cep telefonu ve e-postasını değiştirir.
// T.C., ad, numara, bölüm ve kayıt yılını yalnız Fakülte Yönetimi düzeltir (kullanıcı kararı). Tasarımda yok,
// kayıt formunun alanlarıyla yapıldı (kullanıcı onayıyla). Her değişiklik öğrenciye bağlı işlem kaydına yazılır.
[Authorize(Roles = "Student")]
[Route("Student/Profile/Edit")]
public class StudentContactController : Controller
{
    private readonly AppDbContext _db;

    public StudentContactController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        var form = new RegistrationViewModel
        {
            Iban = RegistrationRules.FormatIban(student.Iban),
            Phone = RegistrationRules.FormatPhone(student.User.Phone),
            Email = student.User.Email
        };
        return View(form);
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(RegistrationViewModel form)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();

        form.Error = RegistrationRules.ValidateContact(form.Iban, form.Phone, form.Email);
        if (form.Error != null) return View(form);

        student.Iban = RegistrationRules.NormalizeIban(form.Iban);
        student.User.Phone = RegistrationRules.NormalizePhone(form.Phone);
        student.User.Email = EmailRules.Clean(form.Email);
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = student.UserId, StudentId = student.Id, Action = "Profil güncellendi",
            Detail = $"{student.User.FullName} IBAN, telefon ve e-posta bilgilerini güncelledi"
        });
        await _db.SaveChangesAsync();

        TempData["ProfileSaved"] = true;
        return RedirectToAction("Index", "StudentProfile");
    }

    private Task<Student?> GetStudentAsync()
    {
        var userId = CurrentUser.Id(User);
        return _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.UserId == userId);
    }
}
