using IskurOtomasyon.Data;
using IskurOtomasyon.Filters;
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
    [LocalModeOnly]   // OBİS'li modda kişi OBİS'ten getirilerek eklenir (StaffObis...FormController)
    public async Task<IActionResult> New()
    {
        return View("Form", await FillListsAsync(new StudentFormViewModel()));
    }

    // NoStore: geçici şifrenin göründüğü cevap tarayıcı geçmişinde/önbellekte saklanmasın
    [HttpPost("New")]
    [LocalModeOnly]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> New(StudentFormViewModel form)
    {
        form.StudentId = null;
        form.Error = await ValidateAsync(form, null);
        if (form.Error != null) return View("Form", await FillListsAsync(form));

        var password = TemporaryPassword.Create();
        var user = new User { Role = UserRole.Student, LoginNo = form.LoginNo!.Trim(), FullName = form.FullName!.Trim(), Email = EmailRules.Clean(form.Email) };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        var student = new Student { User = user, DepartmentId = form.DepartmentId, EducationType = form.EducationType };   // birim sonradan atanır
        _db.Students.Add(student);
        _db.ProgramPeriods.Add(new ProgramPeriod { Student = student, StartDate = DateOnly.FromDateTime(DateTime.Now) });   // bugün başlar: aktif
        Audit.Add(_db, CurrentUser.Id(User), "Öğrenci eklendi", $"{user.FullName} öğrenci olarak eklendi ({user.LoginNo})", student);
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
            NationalId = student.NationalId,
            Iban = student.Iban == null ? null : RegistrationRules.FormatIban(student.Iban),
            Phone = student.User.Phone,
            EnrollmentYear = student.EnrollmentYear
        };
        // Form T.C. ve IBAN'ın tam hâlini gösterir: görüntüleme işlem kaydına yazılır
        if (student.NationalId != null || student.Iban != null)
        {
            Audit.Add(_db, CurrentUser.Id(User), "Kişisel veri görüntülendi", $"{TurkishText.Genitive(student.User.FullName)} bilgileri düzenleme formunda görüntülendi", student);
            await _db.SaveChangesAsync();
        }
        return View("Form", await FillListsAsync(form));
    }

    [HttpPost("{id:int}/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, StudentFormViewModel form)
    {
        var student = await _db.Students.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
        if (student == null) return NotFound();

        form.StudentId = id;
        form.Error = await ValidateAsync(form, student.UserId)
            ?? RegistrationRules.ValidateOptional(form.NationalId, form.Iban, form.Phone, form.EnrollmentYear, DateTime.Now.Year);
        var nationalId = string.IsNullOrWhiteSpace(form.NationalId) ? null : form.NationalId.Trim();
        if (form.Error == null && nationalId != null && await _db.Students.AnyAsync(s => s.NationalId == nationalId && s.Id != id))
        {
            form.Error = "Bu T.C. kimlik numarasıyla kayıtlı başka bir öğrenci var.";
        }
        if (form.Error != null) return View("Form", await FillListsAsync(form));

        // Kayıt formu bilgileri: boş bırakılan alan boş kalır (öğrenci formu henüz doldurmamış olabilir)
        student.NationalId = nationalId;
        student.Iban = string.IsNullOrWhiteSpace(form.Iban) ? null : RegistrationRules.NormalizeIban(form.Iban);
        student.User.Phone = string.IsNullOrWhiteSpace(form.Phone) ? null : RegistrationRules.NormalizePhone(form.Phone);
        student.EnrollmentYear = form.EnrollmentYear;
        student.User.FullName = form.FullName!.Trim();
        student.User.LoginNo = form.LoginNo!.Trim();
        student.User.Email = EmailRules.Clean(form.Email);
        student.DepartmentId = form.DepartmentId;
        student.EducationType = form.EducationType;
        Audit.Add(_db, CurrentUser.Id(User), "Öğrenci güncellendi", $"{TurkishText.Genitive(student.User.FullName)} bilgileri güncellendi", student);
        await _db.SaveChangesAsync();

        TempData["StudentSaved"] = "Öğrenci bilgileri kaydedildi.";   // yönlendirmeden sonra bir kez okunan mesaj
        return RedirectToAction("Index", "StaffStudents", new { id });
    }

    // Biçim kuralları StudentFormRules'ta; numara başka bir öğrencide var mı ve bölüm gerçekten var mı burada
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
        return null;
    }

    // Bölüm listesi kayıt sırasıyla (Öğrenciler sayfasındaki gibi)
    private async Task<StudentFormViewModel> FillListsAsync(StudentFormViewModel form)
    {
        form.Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync();
        return form;
    }

}
