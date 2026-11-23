using IskurOtomasyon.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Personel Öğrenciler sayfası (/Staff/Students): arama, filtreler ve seçili öğrencinin detayı.
// Arama tek bir GET formuyla sunucuda yapılır; JavaScript yok. Veriler StudentListLoader'da hazırlanır.
// Fakülte Yönetimi, bölüm başkanı ve danışman açar; her biri yalnız kendi kapsamını görür (StudentScope).
// Öğrenci ekleme ve düzenleme yalnız Fakülte Yönetimi'nde (StaffStudentFormController).
[Authorize(Roles = "Staff,DepartmentHead,Advisor")]
[Route("Staff/Students")]
public class StaffStudentsController : Controller
{
    private readonly AppDbContext _db;

    public StaffStudentsController(AppDbContext db)
    {
        _db = db;
    }

    // q: ad veya numara; unitId, departmentId, advisorId, education, status (1 aktif, 2 pasif): filtreler; id: sağ panelde
    // gösterilecek öğrenci. Sayı beklenen alanlara sayı olmayan bir değer gelirse (örn. ?id=<script>) değer boş sayılır.
    // select: toplu birim atama için seçim hâli (yalnız Fakülte Yönetimi); bu hâlde detay paneli açılmaz.
    [HttpGet("")]
    public async Task<IActionResult> Index(string? q, int? unitId, int? departmentId, int? advisorId, int? education, int? status, int? id, bool select = false)
    {
        var selectMode = select && User.IsInRole("Staff");
        if (selectMode) id = null;
        var visible = await StudentScope.ForAsync(_db, User);
        if (id != null && !await visible.AnyAsync(s => s.Id == id)) return NotFound();   // kapsam dışı öğrenci adresle açılamaz

        var model = await new StudentListLoader(_db).LoadAsync(visible, q, unitId, departmentId, advisorId, education, status, id);
        model.CanEdit = User.IsInRole("Staff");
        model.SelectMode = selectMode;
        model.CanAssignAdvisor = User.IsInRole("DepartmentHead");   // listesi zaten yalnız kendi bölümü
        if (model.Selected != null) model.IsAdvisorOfSelected = await TaskLoader.IsCurrentAdvisorAsync(_db, CurrentUser.Id(User), model.Selected.Id);
        model.SavedMessage = TempData["StudentSaved"] as string;   // düzenlemeden sonra bir kez gösterilen mesaj
        model.ErrorMessage = TempData["StudentError"] as string;   // toplu atamada öğrenci ya da birim seçilmediyse
        return View(model);
    }
}
