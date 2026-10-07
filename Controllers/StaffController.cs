using Microsoft.AspNetCore.Mvc;

namespace IskurOtomasyon.Controllers;

// Personel sayfaları. Her action, Views/Staff/ altında aynı adlı sayfayı gösterir.
// Giriş zorunluluğu bir sonraki adımda eklenecek.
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
