using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Görev ve danışman notu kuralları (TaskRules): başlık zorunlu, hedef tarih geçmiş olamaz, durum metni.
public class TaskRulesTests
{
    private static readonly DateOnly Today = new(2026, 10, 20);

    [Fact]
    public void Task_needs_title_and_future_or_today_due_date()
    {
        Assert.Null(TaskRules.ValidateTask("Rapor hazırla", null, Today, Today));
        Assert.Equal("Görev başlığı zorunludur.", TaskRules.ValidateTask(" ", null, null, Today));
        Assert.Equal("Hedef tarih bugünden önce olamaz.", TaskRules.ValidateTask("Rapor", null, Today.AddDays(-1), Today));
    }

    [Fact]
    public void General_note_is_required_but_task_evaluation_note_is_optional()
    {
        Assert.Equal("Not boş olamaz.", TaskRules.ValidateNote("", required: true));
        Assert.Null(TaskRules.ValidateNote(null, required: false));
    }

    [Fact]
    public void Status_shows_completed_open_and_overdue()
    {
        Assert.Equal("chip--success", TaskRules.Status(new StudentTask { CompletedAt = Today }, Today).ChipClass);
        Assert.Equal("Tamamlanmadı", TaskRules.Status(new StudentTask { DueDate = Today }, Today).Text);
        Assert.Equal("Tamamlanmadı · hedef geçti", TaskRules.Status(new StudentTask { DueDate = Today.AddDays(-1) }, Today).Text);
    }
}
