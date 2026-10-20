using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Controllers;

// Öğrencinin görevleri ve danışman notları (/Staff/Students/{id}/Tasks). Tasarımda yok (gereksinim §8).
// Danışman görev atar, Tamamlandı/Tamamlanmadı işaretler, tarihli değerlendirme ve not ekler; eski kayıtlar silinmez.
// Bölüm başkanı (kendi bölümü) ve Fakülte Yönetimi salt okur (kullanıcı kararı). Kapsam StudentScope'tan.
[Authorize(Roles = "Staff,DepartmentHead,Advisor")]
[Route("Staff/Students/{id:int}/Tasks")]
public class StaffTasksController : Controller
{
    private readonly AppDbContext _db;

    public StaffTasksController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int id)
    {
        var student = await FindVisibleAsync(id);
        if (student == null) return NotFound();
        return View(await FillAsync(new StudentTasksViewModel { Saved = TempData["TaskSaved"] as string }, student));
    }

    [HttpPost("New")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTask(int id, StudentTasksViewModel form)
    {
        var student = await FindWritableAsync(id);
        if (student == null) return Forbid();

        form.Error = TaskRules.ValidateTask(form.Title, form.Description, form.DueDate, DateOnly.FromDateTime(DateTime.Now));
        if (form.Error != null) return View("Index", await FillAsync(form, student));

        _db.StudentTasks.Add(new StudentTask
        {
            StudentId = id, AdvisorUserId = CurrentUser.Id(User), Title = form.Title!.Trim(),
            Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim(),
            AssignedAt = DateOnly.FromDateTime(DateTime.Now), DueDate = form.DueDate
        });
        await _db.SaveChangesAsync();
        return Done(id, "Görev eklendi.");
    }

    // Değerlendirme: durum (Tamamlandı / Tamamlanmadı) ve isteğe bağlı not; her seferinde yeni satır
    [HttpPost("{taskId:int}/Update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateTask(int id, int taskId, bool completed, string? note)
    {
        var student = await FindWritableAsync(id);
        var task = await _db.StudentTasks.FirstOrDefaultAsync(t => t.Id == taskId && t.StudentId == id);
        if (student == null || task == null) return Forbid();

        var error = TaskRules.ValidateNote(note, required: false);
        if (error != null) return View("Index", await FillAsync(new StudentTasksViewModel { Error = error }, student));

        task.CompletedAt = completed ? task.CompletedAt ?? DateOnly.FromDateTime(DateTime.Now) : null;
        _db.TaskUpdates.Add(new TaskUpdate
        {
            StudentTaskId = task.Id, UserId = CurrentUser.Id(User), IsCompleted = completed,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
        });
        await _db.SaveChangesAsync();
        return Done(id, "Değerlendirme kaydedildi.");
    }

    [HttpPost("Notes")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddNote(int id, StudentTasksViewModel form)
    {
        var student = await FindWritableAsync(id);
        if (student == null) return Forbid();

        form.Error = TaskRules.ValidateNote(form.NoteText, required: true);
        if (form.Error != null) return View("Index", await FillAsync(form, student));

        _db.StudentNotes.Add(new StudentNote { StudentId = id, AuthorUserId = CurrentUser.Id(User), Text = form.NoteText!.Trim() });
        await _db.SaveChangesAsync();
        return Done(id, "Not eklendi.");
    }

    private IActionResult Done(int id, string message)
    {
        TempData["TaskSaved"] = message;
        return RedirectToAction("Index", new { id });
    }

    private async Task<Student?> FindVisibleAsync(int id)
    {
        var visible = await StudentScope.ForAsync(_db, User);
        return await visible.Include(s => s.User).FirstOrDefaultAsync(s => s.Id == id);
    }

    // Yazabilen: kapsamda olan ve öğrencinin güncel danışmanı olan kullanıcı
    private async Task<Student?> FindWritableAsync(int id)
    {
        var student = await FindVisibleAsync(id);
        if (student == null || !await TaskLoader.IsCurrentAdvisorAsync(_db, CurrentUser.Id(User), id)) return null;
        return student;
    }

    private async Task<StudentTasksViewModel> FillAsync(StudentTasksViewModel model, Student student)
    {
        model.StudentId = student.Id;
        model.StudentName = student.User.FullName;
        model.CanWrite = await TaskLoader.IsCurrentAdvisorAsync(_db, CurrentUser.Id(User), student.Id);
        model.Tasks = await TaskLoader.TasksAsync(_db, student.Id, withUpdates: true);
        model.Notes = await TaskLoader.NotesAsync(_db, student.Id);
        return model;
    }
}
