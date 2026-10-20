using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Görev ve danışman notu kuralları. Hata varsa mesajı, yoksa null verir. Görevin durumu iki türlüdür:
// Tamamlandı (CompletedAt dolu) ya da Tamamlanmadı; hedef tarihi geçmiş tamamlanmamış görev ayrıca belirtilir.
public static class TaskRules
{
    public const int MaxTitleLength = 100;
    public const int MaxTextLength = 1000;

    public static string? ValidateTask(string? title, string? description, DateOnly? dueDate, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(title)) return "Görev başlığı zorunludur.";
        if (title.Trim().Length > MaxTitleLength) return $"Başlık en fazla {MaxTitleLength} karakter olabilir.";
        if (description != null && description.Trim().Length > MaxTextLength) return $"Açıklama en fazla {MaxTextLength} karakter olabilir.";
        if (dueDate != null && dueDate < today) return "Hedef tarih bugünden önce olamaz.";
        return null;
    }

    // Not: görev değerlendirmesinde isteğe bağlı, genel notta zorunlu
    public static string? ValidateNote(string? text, bool required)
    {
        if (required && string.IsNullOrWhiteSpace(text)) return "Not boş olamaz.";
        if (text != null && text.Trim().Length > MaxTextLength) return $"Not en fazla {MaxTextLength} karakter olabilir.";
        return null;
    }

    public static (string Text, string ChipClass) Status(StudentTask task, DateOnly today)
    {
        if (task.CompletedAt != null) return ($"Tamamlandı · {task.CompletedAt.Value:d MMM}", "chip--success");
        if (task.DueDate != null && task.DueDate < today) return ("Tamamlanmadı · hedef geçti", "chip--error");
        return ("Tamamlanmadı", "chip--warning");
    }
}
