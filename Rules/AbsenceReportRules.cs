using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Devamsızlık bildirimi kuralları. Yol: danışman bildirir → bölüm başkanı inceler, gerekirse dekanlığa iletir ya da
// kapatır → dekanlık (Fakülte Yönetimi) kapatır. Hata varsa mesajı, yoksa null verir.
public static class AbsenceReportRules
{
    public const int MaxDescriptionLength = 1000;
    public const int MaxNoteLength = 500;

    public static string? ValidateNew(DateOnly? start, DateOnly? end, string? description, DateOnly today)
    {
        if (start == null || end == null) return "Başlangıç ve bitiş tarihini girin.";
        if (end < start) return "Bitiş tarihi başlangıçtan önce olamaz.";
        if (end > today) return "Devamsızlık bugünden sonraki bir gün için bildirilemez.";
        if (string.IsNullOrWhiteSpace(description)) return "Açıklama zorunludur.";
        if (description.Trim().Length > MaxDescriptionLength) return $"Açıklama en fazla {MaxDescriptionLength} karakter olabilir.";
        return null;
    }

    // Bölüm başkanı yalnız kendisindeki bildirimi iletir; kapatma: bölüm başkanı kendisindekini, dekanlık kendisindekini
    public static bool CanForward(UserRole role, ReportStatus status) => role == UserRole.DepartmentHead && status == ReportStatus.AtDepartmentHead;

    public static bool CanClose(UserRole role, ReportStatus status)
    {
        if (role == UserRole.DepartmentHead) return status == ReportStatus.AtDepartmentHead;
        if (role == UserRole.Staff) return status == ReportStatus.AtDean;
        return false;
    }

    // Kapatırken not zorunlu (ne karar verildi), iletirken isteğe bağlı
    public static string? ValidateNote(string? note, bool required)
    {
        if (required && string.IsNullOrWhiteSpace(note)) return "Kapatırken sonucu kısaca yazın.";
        if (note != null && note.Trim().Length > MaxNoteLength) return $"Not en fazla {MaxNoteLength} karakter olabilir.";
        return null;
    }

    public static (string Text, string ChipClass) Status(ReportStatus status)
    {
        if (status == ReportStatus.AtDepartmentHead) return ("Birim yetkilisinde", "chip--warning");
        if (status == ReportStatus.AtDean) return ("Dekanlıkta", "chip--error");
        return ("Kapatıldı", "");
    }
}
