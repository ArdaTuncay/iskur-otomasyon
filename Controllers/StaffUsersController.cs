using System.Globalization;
using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Kullanıcılar sayfası (/Staff/Users): personel hesaplarının listesi. Tasarımda yok, mevcut tasarım diliyle yapıldı (kullanıcı onayıyla).
// Yalnız Fakülte Yönetimi açar. Ekleme ve düzenleme StaffUserFormController'dadır.
[Authorize(Roles = "Staff")]
[Route("Staff/Users")]
public class StaffUsersController : Controller
{
    private readonly AppDbContext _db;

    public StaffUsersController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var users = await _db.Users.Include(u => u.Department).Where(u => u.Role != UserRole.Student).ToListAsync();

        // Önce role göre (Fakülte Yönetimi, bölüm başkanı, danışman), sonra Türkçe alfabe sırasıyla ada göre
        var turkish = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: false);
        var ordered = users.OrderBy(u => u.Role).ThenBy(u => u.FullName, turkish);

        var model = new StaffUsersViewModel { SavedMessage = TempData["UserSaved"] as string };
        foreach (var user in ordered)
        {
            model.Rows.Add(new StaffUserRow
            {
                Id = user.Id,
                Name = user.FullName,
                LoginNo = user.LoginNo,
                Role = UserFormRules.RoleName(user.Role),
                Department = user.Department?.Name ?? "—",
                Email = user.Email ?? "—"
            });
        }
        return View(model);
    }
}
