using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using IskurOtomasyon.Models;

namespace IskurOtomasyon.Controllers;

// Ana adres (/): girişi yoksa giriş sayfasına, varsa rolüne uygun sayfaya yönlendirir. Ayrıca hata sayfasını gösterir.
public class HomeController : Controller
{
    public IActionResult Index()
    {
        if (User.IsInRole("Student")) return RedirectToAction("Index", "Student");
        if (User.IsInRole("Staff")) return RedirectToAction("Index", "Staff");
        // Bölüm başkanı ve danışmanın ilk sayfası Öğrenciler (yalnız kendi kapsamındaki öğrenciler); diğerleri yan menüde
        if (User.IsInRole("DepartmentHead") || User.IsInRole("Advisor")) return RedirectToAction("Index", "StaffStudents");
        return RedirectToAction("Login", "Account");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    // code: Program.cs'teki UseStatusCodePagesWithReExecute'ten gelen durum kodu (404, 429 gibi); hata durumunda boş
    public IActionResult Error(int? code)
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
            IsNotFound = code == 404,
            IsTooManyRequests = code == 429
        });
    }
}
