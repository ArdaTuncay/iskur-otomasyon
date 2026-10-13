using IskurOtomasyon.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IskurOtomasyon.Controllers;

// Personel Öğrenciler sayfası (/Staff/Students): arama, filtreler ve seçili öğrencinin detayı.
// Arama tek bir GET formuyla sunucuda yapılır; JavaScript yok. Veriler StudentListLoader'da hazırlanır.
// Öğrenci ekleme ve düzenleme StaffStudentFormController'dadır.
[Authorize(Roles = "Staff")]
[Route("Staff/Students")]
public class StaffStudentsController : Controller
{
    private readonly AppDbContext _db;

    public StaffStudentsController(AppDbContext db)
    {
        _db = db;
    }

    // q: ad veya numara; unitId, departmentId, education: filtreler; id: sağ panelde gösterilecek öğrenci.
    // Sayı beklenen alanlara sayı olmayan bir değer gelirse (örn. ?id=<script>) değer boş sayılır.
    [HttpGet("")]
    public async Task<IActionResult> Index(string? q, int? unitId, int? departmentId, int? education, int? id)
    {
        var model = await new StudentListLoader(_db).LoadAsync(q, unitId, departmentId, education, id);
        model.SavedMessage = TempData["StudentSaved"] as string;   // düzenlemeden sonra bir kez gösterilen mesaj
        return View(model);
    }
}
