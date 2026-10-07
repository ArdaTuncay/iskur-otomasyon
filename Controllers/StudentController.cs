using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IskurOtomasyon.Controllers;

// Öğrenci sayfaları. Her action, Views/Student/ altında aynı adlı sayfayı gösterir.
// [Authorize]: sadece "Student" rolündekiler girebilir; girişsiz ya da başka roldeki giriş sayfasına yönlendirilir.
[Authorize(Roles = "Student")]
public class StudentController : Controller
{
    public IActionResult Index() => View();       // Ana Sayfa
    public IActionResult Selection() => View();   // Günlerim (Çalışma Günü Seçimi)
    public IActionResult Qr() => View();          // QR ile Giriş / Çıkış
    public IActionResult Requests() => View();    // Talepler (İzin / Mazeret)
    public IActionResult Profile() => View();     // Profil
}
