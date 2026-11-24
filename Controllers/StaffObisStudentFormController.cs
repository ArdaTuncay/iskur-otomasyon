using IskurOtomasyon.Data;
using IskurOtomasyon.Filters;
using IskurOtomasyon.Models;
using IskurOtomasyon.Obis;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// OBİS'li modda öğrenci ekleme (/Staff/Students/FromObis; 24 Kasım, toplantı madde 9): yalnız öğrenci numarası yazılır,
// bilgiler OBİS'ten gelir (ad, e-posta, bölüm, öğrenim türü, telefon, T.C., kayıt yılı). Geçici şifre yok; öğrenci OBİS
// şifresiyle girer ve ilk girişte yalnız IBAN'ını yazar. Kayıtlı moddaki ekleme formu StaffStudentFormController'dadır.
[Authorize(Roles = "Staff")]
[ObisModeOnly]
[Route("Staff/Students/FromObis")]
public class StaffObisStudentFormController : Controller
{
    private readonly AppDbContext _db;
    private readonly IObisClient _obis;

    public StaffObisStudentFormController(AppDbContext db, IObisClient obis)
    {
        _db = db;
        _obis = obis;
    }

    // no verilirse "OBİS'ten getir" yapılmıştır: bilgiler kartta gösterilir
    [HttpGet("")]
    public async Task<IActionResult> Index(string? no)
    {
        var model = new ObisAddViewModel { LoginNo = no?.Trim() };
        if (!string.IsNullOrEmpty(model.LoginNo)) await FetchAsync(model);
        model.Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync();
        return View(model);
    }

    // Bilgiler formdan değil, OBİS'ten yeniden alınır (gizli alanlar değiştirilebilir)
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(string? loginNo, int departmentId)
    {
        var model = new ObisAddViewModel { LoginNo = loginNo?.Trim() };
        await FetchAsync(model);
        model.DepartmentId = departmentId;
        if (model.Error == null && !await _db.Departments.AnyAsync(d => d.Id == departmentId)) model.Error = "Bölümü seçin.";
        if (model.Error != null || model.Person == null)
        {
            model.Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync();
            return View("Index", model);
        }

        var person = model.Person;
        var user = new User { Role = UserRole.Student, LoginNo = person.LoginNo, FullName = person.FullName, Email = person.Email, Phone = person.Phone };
        var student = new Student
        {
            User = user, DepartmentId = departmentId, EducationType = person.EducationType ?? EducationType.First,
            NationalId = person.NationalId, EnrollmentYear = person.EnrollmentYear   // IBAN'ı öğrenci ilk girişte yazar
        };
        _db.Students.Add(student);
        _db.ProgramPeriods.Add(new ProgramPeriod { Student = student, StartDate = DateOnly.FromDateTime(DateTime.Now) });   // bugün başlar: aktif
        Audit.Add(_db, CurrentUser.Id(User), "Öğrenci eklendi", $"{user.FullName} öğrenci olarak OBİS'ten eklendi ({user.LoginNo})", student);
        await _db.SaveChangesAsync();

        TempData["StudentSaved"] = $"{user.FullName} eklendi. Öğrenci OBİS şifresiyle girer; çalışacağı birimi buradan atayın.";
        return RedirectToAction("Index", "StaffStudents", new { id = student.Id });
    }

    // OBİS'ten getirir ve eklenip eklenemeyeceğine bakar; sorun varsa model.Error dolar
    private async Task FetchAsync(ObisAddViewModel model)
    {
        if (string.IsNullOrEmpty(model.LoginNo)) { model.Error = "Öğrenci numarasını yazın."; return; }
        try
        {
            model.Person = await _obis.FindAsync(model.LoginNo);
        }
        catch (ObisUnavailableException)
        {
            model.Error = "OBİS'e şu an ulaşılamıyor. Biraz sonra tekrar deneyin.";
            return;
        }
        if (model.Person == null) { model.Error = "Bu numarayla OBİS'te kimse bulunamadı."; return; }
        if (!model.Person.IsStudent) { model.Error = "Bu numara OBİS'te öğrenciye ait değil. Personeli Kullanıcılar sayfasından ekleyin."; return; }
        if (await _db.Users.AnyAsync(u => u.Role == UserRole.Student && u.LoginNo == model.LoginNo))
        {
            model.Error = "Bu öğrenci sistemde zaten kayıtlı.";
            return;
        }
        if (model.Person.NationalId != null && await _db.Students.AnyAsync(s => s.NationalId == model.Person.NationalId))
        {
            model.Error = "Bu T.C. kimlik numarasıyla kayıtlı başka bir öğrenci var.";
            return;
        }
        var department = await ObisDepartments.MatchAsync(_db, model.Person.DepartmentName);
        model.DepartmentMatched = department != null;
        model.DepartmentId = department?.Id ?? 0;
        model.CanAdd = true;
    }
}
