using IskurOtomasyon.Data;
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
    public async Task<IActionResult> New()
    {
        return View("Form", await FillListsAsync(new UserFormViewModel()));
    }

    // NoStore: geçici şifrenin göründüğü cevap tarayıcı geçmişinde/önbellekte saklanmasın
    [HttpPost("New")]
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
        Log("Kullanıcı eklendi", $"{user.FullName} {UserFormRules.RoleName(user.Role)} olarak eklendi ({user.LoginNo})");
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
        Log("Kullanıcı güncellendi", $"{TurkishText.Genitive(user.FullName)} bilgileri güncellendi ({UserFormRules.RoleName(user.Role)})");
        await _db.SaveChangesAsync();

        TempData["UserSaved"] = "Kullanıcı bilgileri kaydedildi.";
        return RedirectToAction("Index", "StaffUsers");
    }

    // Biçim kuralları UserFormRules'ta; sicil numarasının tekliği, bölüm ve bölümün tek başkanı burada
    private async Task<string?> ValidateAsync(UserFormViewModel form, User? existing)
    {
        var error = UserFormRules.Validate(form.FullName, form.LoginNo, form.Email, form.Role, form.DepartmentId);
        if (error != null) return error;

        // Kendi rolünü değiştiren kişi yetkisini kaybedip kendini dışarıda bırakmasın
        var myId = CurrentUser.Id(User);
        if (existing != null && existing.Id == myId && form.Role != existing.Role) return "Kendi rolünüzü değiştiremezsiniz.";

        var ownId = existing?.Id;
        var loginNo = form.LoginNo!.Trim();
        if (await _db.Users.AnyAsync(u => u.Role != UserRole.Student && u.LoginNo == loginNo && u.Id != ownId))
        {
            return "Bu sicil numarasıyla kayıtlı başka bir personel var.";
        }
        // Öğrencisi olan danışman Fakülte Yönetimi'ne ya da başka bölüme geçirilemez: öğrencinin danışmanı bölümünden olmalı
        if (existing != null && await _db.AdvisorAssignments.AnyAsync(a => a.AdvisorUserId == existing.Id && a.EndDate == null))
        {
            var stillAdvisor = form.Role != UserRole.Staff && form.DepartmentId == existing.DepartmentId;
            if (!stillAdvisor) return "Bu kişinin danışmanı olduğu öğrenciler var; önce bu öğrencilere başka danışman atanmalı.";
        }
        if (form.Role == UserRole.Staff) return null;

        if (!await _db.Departments.AnyAsync(d => d.Id == form.DepartmentId)) return "Bölüm başkanı ve danışman için bölümü seçin.";
        if (form.Role == UserRole.DepartmentHead)
        {
            var head = await _db.Users.FirstOrDefaultAsync(u => u.Role == UserRole.DepartmentHead && u.DepartmentId == form.DepartmentId && u.Id != ownId);
            if (head != null) return $"Bu bölümün zaten bir başkanı var: {head.FullName}.";
        }
        return null;
    }

    private async Task<UserFormViewModel> FillListsAsync(UserFormViewModel form)
    {
        form.Departments = await _db.Departments.OrderBy(d => d.Id).ToListAsync();
        return form;
    }

    private void Log(string action, string detail)
    {
        var userId = CurrentUser.Id(User);
        _db.AuditLogs.Add(new AuditLog { UserId = userId, Action = action, Detail = detail });
    }
}
