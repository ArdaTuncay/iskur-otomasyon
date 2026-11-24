using IskurOtomasyon.Data;
using IskurOtomasyon.Filters;
using IskurOtomasyon.Models;
using IskurOtomasyon.Obis;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// OBİS'li modda personel ekleme (/Staff/Users/FromObis; 24 Kasım, toplantı madde 9): sicil numarası yazılır, ad, e-posta
// ve bölüm OBİS'ten gelir; rol ve (Fakülte Yönetimi dışında) bölüm seçilir. Geçici şifre yok, kişi OBİS şifresiyle girer.
// Kontroller Kayıtlı moddaki formla aynı (PersonnelChecks). Kayıtlı moddaki form StaffUserFormController'dadır.
[Authorize(Roles = "Staff")]
[ObisModeOnly]
[Route("Staff/Users/FromObis")]
public class StaffObisUserFormController : Controller
{
    private readonly AppDbContext _db;
    private readonly IObisClient _obis;

    public StaffObisUserFormController(AppDbContext db, IObisClient obis)
    {
        _db = db;
        _obis = obis;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string? no)
    {
        var model = new ObisAddViewModel { LoginNo = no?.Trim() };
        if (!string.IsNullOrEmpty(model.LoginNo)) await FetchAsync(model);
        model.Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync();
        return View(model);
    }

    // Ad ve e-posta formdan değil, OBİS'ten yeniden alınır
    [HttpPost("")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(string? loginNo, UserRole role, int departmentId)
    {
        var model = new ObisAddViewModel { LoginNo = loginNo?.Trim() };
        await FetchAsync(model);
        model.Role = role;
        model.DepartmentId = departmentId;
        if (model.Error == null && model.Person != null)
        {
            var form = new UserFormViewModel
            {
                FullName = model.Person.FullName, LoginNo = model.Person.LoginNo, Email = model.Person.Email, Role = role, DepartmentId = departmentId
            };
            model.Error = await PersonnelChecks.ValidateAsync(_db, form, null, CurrentUser.Id(User));
        }
        if (model.Error != null || model.Person == null)
        {
            model.Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync();
            return View("Index", model);
        }

        var user = new User { Role = role, LoginNo = model.Person.LoginNo, FullName = model.Person.FullName, Email = model.Person.Email };
        user.DepartmentId = role == UserRole.Staff ? null : departmentId;   // Fakülte Yönetimi'nin bölümü yok
        _db.Users.Add(user);
        Audit.Add(_db, CurrentUser.Id(User), "Kullanıcı eklendi", $"{user.FullName} {UserFormRules.RoleName(role)} olarak OBİS'ten eklendi ({user.LoginNo})");
        await _db.SaveChangesAsync();

        TempData["UserSaved"] = $"{user.FullName} {UserFormRules.RoleName(role)} olarak eklendi. OBİS şifresiyle girer.";
        return RedirectToAction("Index", "StaffUsers");
    }

    // OBİS'ten getirir; öğrenci numarası ya da zaten kayıtlı personel ise model.Error dolar
    private async Task FetchAsync(ObisAddViewModel model)
    {
        if (string.IsNullOrEmpty(model.LoginNo)) { model.Error = "Sicil numarasını yazın."; return; }
        try
        {
            model.Person = await _obis.FindAsync(model.LoginNo);
        }
        catch (ObisUnavailableException)
        {
            model.Error = "OBİS'e şu an ulaşılamıyor. Biraz sonra tekrar deneyin.";
            return;
        }
        if (model.Person == null) { model.Error = "Bu sicil numarasıyla OBİS'te kimse bulunamadı."; return; }
        if (model.Person.IsStudent) { model.Error = "Bu numara OBİS'te bir öğrenciye ait. Öğrenciyi Öğrenciler sayfasından ekleyin."; return; }
        if (await _db.Users.AnyAsync(u => u.Role != UserRole.Student && u.LoginNo == model.LoginNo))
        {
            model.Error = "Bu sicil numarasıyla kayıtlı bir personel zaten var.";
            return;
        }
        var department = await ObisDepartments.MatchAsync(_db, model.Person.DepartmentName);
        model.DepartmentMatched = department != null;
        model.DepartmentId = department?.Id ?? 0;
        model.CanAdd = true;
    }
}
