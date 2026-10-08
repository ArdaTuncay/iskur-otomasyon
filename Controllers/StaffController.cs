using IskurOtomasyon.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IskurOtomasyon.Controllers;

// Personel sayfaları. Her action, Views/Staff/ altında aynı adlı sayfayı gösterir.
// [Authorize]: sadece "Staff" rolündekiler girebilir; girişsiz ya da başka roldeki giriş sayfasına yönlendirilir.
[Authorize(Roles = "Staff")]
public class StaffController : Controller
{
    private readonly AppDbContext _db;

    public StaffController(AppDbContext db)
    {
        _db = db;
    }

    // Genel Bakış: bugünün sayıları ve çalışma listesi (hesaplar DashboardLoader'da)
    public async Task<IActionResult> Index()
    {
        var model = await new DashboardLoader(_db).LoadAsync();
        return View(model);
    }

    public IActionResult Students() => View();    // Öğrenciler
    public IActionResult Units() => View();       // Birimler ve Kontenjan
    // Onaylar sayfası StaffApprovalsController'dadır
    // QR Ekranı StaffQrController'dadır
    public IActionResult Reports() => View();     // Raporlar
    public IActionResult Settings() => View();    // Ayarlar
}
