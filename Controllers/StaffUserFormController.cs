using IskurOtomasyon.Data;
using IskurOtomasyon.Filters;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Fakülte Yönetimi'nin personel hesabı (Fakülte Yönetimi, bölüm başkanı, danışman) eklediği ve düzenlediği form
// (/Staff/Users/New, /Staff/Users/{id}/Edit). Öğrenci formuyla aynı düzen; yeni hesabın ilk şifresi rastgele üretilir
// ve bir kez gösterilir. Silme yok: geçmiş kayıtlar (kararlar, atamalar) kullanıcıya bağlı.
[Authorize(Roles = "Staff")]
[Route("Staff/Users")]
public class StaffUserFormController : Controller
{
    private readonly AppDbContext _db;

    public StaffUserFormController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("New")]
    [LocalModeOnly]   // OBİS'li modda kişi OBİS'ten getirilerek eklenir (StaffObis...FormController)
    public async Task<IActionResult> New()
    {
        return View("Form", await FillListsAsync(new UserFormViewModel()));
    }

    // NoStore: geçici şifrenin göründüğü cevap tarayıcı geçmişinde/önbellekte saklanmasın
    [HttpPost("New")]
    [LocalModeOnly]
    [ValidateAntiForgeryToken]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> New(UserFormViewModel form)
    {
        form.UserId = null;
        form.Error = await ValidateAsync(form, null);
        if (form.Error != null) return View("Form", await FillListsAsync(form));

        var password = TemporaryPassword.Create();
        var user = new User { Role = form.Role, LoginNo = form.LoginNo!.Trim(), FullName = form.FullName!.Trim(), Email = EmailRules.Clean(form.Email) };
        user.DepartmentId = form.Role == UserRole.Staff ? null : form.DepartmentId;   // Fakülte Yönetimi'nin bölümü yok
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        _db.Users.Add(user);
        Audit.Add(_db, CurrentUser.Id(User), "Kullanıcı eklendi", $"{user.FullName} {UserFormRules.RoleName(user.Role)} olarak eklendi ({user.LoginNo})");
        await _db.SaveChangesAsync();

        // Yönlendirme yapılmaz: şifre sadece bu cevapta görünür, TempData'ya ya da veritabanına düz yazılmaz
        return View("Created", new UserCreatedViewModel { FullName = user.FullName, LoginNo = user.LoginNo, TemporaryPassword = password });
    }

    [HttpGet("{id:int}/Edit")]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role != UserRole.Student);
        if (user == null) return NotFound();

        var form = new UserFormViewModel
        {
            UserId = id, FullName = user.FullName, LoginNo = user.LoginNo, Email = user.Email,
            Role = user.Role, DepartmentId = user.DepartmentId ?? 0
        };
        return View("Form", await FillListsAsync(form));
    }

    [HttpPost("{id:int}/Edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserFormViewModel form)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && u.Role != UserRole.Student);
        if (user == null) return NotFound();

        form.UserId = id;
        form.Error = await ValidateAsync(form, user);
        if (form.Error != null) return View("Form", await FillListsAsync(form));

        user.FullName = form.FullName!.Trim();
        user.LoginNo = form.LoginNo!.Trim();
        user.Email = EmailRules.Clean(form.Email);
        user.Role = form.Role;
        user.DepartmentId = form.Role == UserRole.Staff ? null : form.DepartmentId;
        Audit.Add(_db, CurrentUser.Id(User), "Kullanıcı güncellendi", $"{TurkishText.Genitive(user.FullName)} bilgileri güncellendi ({UserFormRules.RoleName(user.Role)})");
        await _db.SaveChangesAsync();

        TempData["UserSaved"] = "Kullanıcı bilgileri kaydedildi.";
        return RedirectToAction("Index", "StaffUsers");
    }

    // Biçim kuralları UserFormRules'ta; sicil numarasının tekliği, bölüm ve bölümün tek başkanı PersonnelChecks'te
    private Task<string?> ValidateAsync(UserFormViewModel form, User? existing)
    {
        return PersonnelChecks.ValidateAsync(_db, form, existing, CurrentUser.Id(User));
    }

    private async Task<UserFormViewModel> FillListsAsync(UserFormViewModel form)
    {
        form.Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync();
        return form;
    }

}
