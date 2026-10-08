using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// İzin / mazeret talebinin kuralları. Talep kaydedilmeden önce sunucuda çalışır; hata varsa mesajı, yoksa null verir.
// İzin: önceden planlanır, başlangıç bugün veya sonrası, bitiş başlangıçtan önce olamaz.
// Mazeret: beklenmedik durum, tek gün; bugün veya son 7 gün içinde, gelecek tarih olamaz.
public static class RequestRules
{
    public const int MaxDescriptionLength = 500;
    public const int ExcuseDaysBack = 7;

    public static string? Validate(RequestType type, DateOnly? start, DateOnly? end, string? description,
        List<AbsenceRequest> existingRequests, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(description)) return "Açıklama zorunludur.";
        if (description.Trim().Length > MaxDescriptionLength) return $"Açıklama en fazla {MaxDescriptionLength} karakter olabilir.";

        if (type == RequestType.Leave)
        {
            if (start == null || end == null) return "Başlangıç ve bitiş tarihini seçin.";
            if (start < today) return "İzin başlangıcı bugün veya sonrası olmalı.";
            if (end < start) return "Bitiş tarihi başlangıçtan önce olamaz.";
        }
        else
        {
            if (start == null) return "Tarihi seçin.";
            if (start > today) return "Mazeret gelecek bir tarih için bildirilemez.";
            if (start < today.AddDays(-ExcuseDaysBack)) return $"Mazeret en fazla {ExcuseDaysBack} gün geriye bildirilebilir.";
            end = start;   // mazeret tek gündür
        }

        // Aynı öğrencinin bu tarihlerle çakışan bekleyen ya da onaylı başka bir talebi olamaz
        foreach (var request in existingRequests)
        {
            var active = request.Status == ApprovalStatus.Pending || request.Status == ApprovalStatus.Approved;
            if (active && request.StartDate <= end && start <= request.EndDate)
            {
                return "Bu tarihlerde zaten bir talebin var.";
            }
        }
        return null;
    }
}
