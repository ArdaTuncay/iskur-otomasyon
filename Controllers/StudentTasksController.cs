using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin "Görevlerim" sayfası (/Student/Tasks). Tasarımda yok (gereksinim §4): danışmanın verdiği görevler,
// atanma ve hedef tarihi, Tamamlandı/Tamamlanmadı. Değerlendirme notları gösterilmez (kullanıcı kararı).
[Authorize(Roles = "Student")]
[Route("Student/Tasks")]
public class StudentTasksController : Controller
{
    private readonly AppDbContext _db;

    public StudentTasksController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var userId = CurrentUser.Id(User);
        var student = await _db.Students.FirstOrDefaultAsync(s => s.UserId == userId);
        if (student == null) return Forbid();

        var model = new StudentTasksViewModel { Tasks = await TaskLoader.TasksAsync(_db, student.Id, withUpdates: false) };
        return View(model);
    }
}
