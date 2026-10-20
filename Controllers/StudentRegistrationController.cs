using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin ilk girişteki kayıt formu (/Student/Register). Tasarımda yok, öğrenci formlarının bileşenleriyle yapıldı
// (kullanıcı onayıyla). Form tamamlanana kadar diğer öğrenci sayfaları buraya yönlendirir (RegistrationRequiredFilter).
// Öğrenci T.C., IBAN, telefon, e-posta ve kayıt yılını girer; ad, numara ve bölüm Fakülte Yönetimi'nden gelir.
[Authorize(Roles = "Student")]
[Route("Student/Register")]
public class StudentRegistrationController : Controller
{
    private readonly AppDbContext _db;

    public StudentRegistrationController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? returnUrl)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();
        if (student.RegisteredAt != null) return RedirectToAction("Index", "Student");   // zaten tamamlandı

        var model = Fill(new RegistrationViewModel { Email = student.User.Email, ReturnUrl = returnUrl }, student);
        return View(model);
    }

    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(RegistrationViewModel form)
    {
        var student = await GetStudentAsync();
        if (student == null) return Forbid();
        if (student.RegisteredAt != null) return RedirectToAction("Index", "Student");

        var nationalId = form.NationalId?.Trim() ?? "";
        form.Error = RegistrationRules.Validate(nationalId, form.Iban, form.Phone, form.Email, form.EnrollmentYear, DateTime.Now.Year);
        if (form.Error == null && await _db.Students.AnyAsync(s => s.NationalId == nationalId && s.Id != student.Id))
        {
            form.Error = "Bu T.C. kimlik numarasıyla kayıtlı başka bir öğrenci var.";
        }
        if (form.Error != null) return View(Fill(form, student));

        student.NationalId = nationalId;
        student.Iban = RegistrationRules.NormalizeIban(form.Iban);
        student.User.Phone = RegistrationRules.NormalizePhone(form.Phone);
        student.User.Email = EmailRules.Clean(form.Email);
        student.EnrollmentYear = form.EnrollmentYear;
        student.RegisteredAt = DateTime.UtcNow;
        _db.AuditLogs.Add(new AuditLog
        {
            UserId = student.UserId, StudentId = student.Id, Action = "Kayıt formu tamamlandı",
            Detail = $"{student.User.FullName} kayıt formunu tamamladı"
        });
        await _db.SaveChangesAsync();

        // Girişten önce açmak istediği sayfaya (örn. QR bağlantısı) döner; sadece bu sitenin adresleri
        if (!string.IsNullOrEmpty(form.ReturnUrl) && Url.IsLocalUrl(form.ReturnUrl)) return LocalRedirect(form.ReturnUrl);
        return RedirectToAction("Index", "Student");
    }

    private Task<Student?> GetStudentAsync()
    {
        var userId = CurrentUser.Id(User);
        return _db.Students.Include(s => s.User).Include(s => s.Department).FirstOrDefaultAsync(s => s.UserId == userId);
    }

    private static RegistrationViewModel Fill(RegistrationViewModel form, Student student)
    {
        form.FullName = student.User.FullName;
        form.StudentNo = student.User.LoginNo;
        form.Department = student.Department.Name;
        return form;
    }
}
