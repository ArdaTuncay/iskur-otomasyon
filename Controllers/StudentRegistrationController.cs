using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Obis;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin ilk girişteki kayıt formu (/Student/Register). Tasarımda yok, öğrenci formlarının bileşenleriyle yapıldı
// (kullanıcı onayıyla). Form tamamlanana kadar diğer öğrenci sayfaları buraya yönlendirir (RegistrationRequiredFilter).
// Kayıtlı mod: öğrenci T.C., IBAN, telefon, e-posta ve kayıt yılını girer; ad, numara ve bölüm Fakülte Yönetimi'nden gelir.
// OBİS'li mod (24 Kasım): bilgiler OBİS'ten geldiği için yalnız IBAN sorulur (telefon/e-posta OBİS'te yoksa onlar da).
[Authorize(Roles = "Student")]
[Route("Student/Register")]
public class StudentRegistrationController : Controller
{
    private readonly AppDbContext _db;
    private readonly AuthMode _mode;

    public StudentRegistrationController(AppDbContext db, AuthMode mode)
    {
        _db = db;
        _mode = mode;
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

        if (_mode.IsObis) return await SaveObisAsync(form, student);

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
        return await CompleteAsync(form, student);
    }

    // OBİS'li mod: IBAN (ve OBİS'te yoksa telefon/e-posta); T.C. ve kayıt yılı OBİS'ten geldi
    private async Task<IActionResult> SaveObisAsync(RegistrationViewModel form, Student student)
    {
        var phone = student.User.Phone ?? form.Phone;
        var email = student.User.Email ?? form.Email;
        form.Error = RegistrationRules.ValidateContact(form.Iban, phone, email);
        if (form.Error != null) return View(Fill(form, student));

        student.Iban = RegistrationRules.NormalizeIban(form.Iban);
        student.User.Phone = RegistrationRules.NormalizePhone(phone);
        student.User.Email = EmailRules.Clean(email);
        student.RegisteredAt = DateTime.UtcNow;
        return await CompleteAsync(form, student);
    }

    private async Task<IActionResult> CompleteAsync(RegistrationViewModel form, Student student)
    {
        Audit.Add(_db, student.UserId, "Kayıt formu tamamlandı", $"{student.User.FullName} kayıt formunu tamamladı", student);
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

    private RegistrationViewModel Fill(RegistrationViewModel form, Student student)
    {
        form.AskPhone = !_mode.IsObis || student.User.Phone == null;
        form.AskEmail = !_mode.IsObis || student.User.Email == null;
        form.FullName = student.User.FullName;
        form.StudentNo = student.User.LoginNo;
        form.Department = student.Department.Name;
        return form;
    }
}
