using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IskurOtomasyon.Controllers;

// Personel sayfaları. Her action, Views/Staff/ altında aynı adlı sayfayı gösterir.
// [Authorize]: sadece "Staff" rolündekiler girebilir; girişsiz ya da başka roldeki giriş sayfasına yönlendirilir.
[Authorize(Roles = "Staff")]
public class StaffController : Controller
{
    public IActionResult Index() => View();       // Genel Bakış
    public IActionResult Students() => View();    // Öğrenciler
    public IActionResult Units() => View();       // Birimler ve Kontenjan
    public IActionResult Approvals() => View();   // Onaylar
    public IActionResult Qr() => View();          // QR Ekranı
    public IActionResult Reports() => View();     // Raporlar
    public IActionResult Settings() => View();    // Ayarlar
}
