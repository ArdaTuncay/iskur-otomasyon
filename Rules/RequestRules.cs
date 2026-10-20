using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// İzin / mazeret / sağlık raporu talebinin kuralları. Talep kaydedilmeden önce sunucuda çalışır; hata varsa mesajı, yoksa null verir.
// İzin: önceden planlanır, başlangıç bugün veya sonrası, bitiş başlangıçtan önce olamaz.
// Mazeret: beklenmedik durum, tek gün; bugün veya son 7 gün içinde, gelecek tarih olamaz.
// Sağlık raporu: tarih aralığı; rapor sonradan getirilebildiği için başlangıç en fazla 7 gün geride olabilir.
public static class RequestRules
{
    public const int MaxReasonLength = 200;
    public const int MaxDescriptionLength = 500;
    public const int DaysBack = 7;

    public static string? Validate(RequestType type, DateOnly? start, DateOnly? end, string? reason, string? description,
        List<AbsenceRequest> existingRequests, DateOnly today)
    {
        if (!Enum.IsDefined(type)) return "Talep türü geçersiz.";
        if (string.IsNullOrWhiteSpace(reason)) return "Gerekçe zorunludur.";
        if (reason.Trim().Length > MaxReasonLength) return $"Gerekçe en fazla {MaxReasonLength} karakter olabilir.";
        if (description != null && description.Trim().Length > MaxDescriptionLength) return $"Açıklama en fazla {MaxDescriptionLength} karakter olabilir.";

        if (type == RequestType.Excuse)
        {
            if (start == null) return "Tarihi seçin.";
            if (start > today) return "Mazeret gelecek bir tarih için bildirilemez.";
            if (start < today.AddDays(-DaysBack)) return $"Mazeret en fazla {DaysBack} gün geriye bildirilebilir.";
            end = start;   // mazeret tek gündür
        }
        else
        {
            if (start == null || end == null) return "Başlangıç ve bitiş tarihini seçin.";
            if (end < start) return "Bitiş tarihi başlangıçtan önce olamaz.";
            if (type == RequestType.Leave && start < today) return "İzin başlangıcı bugün veya sonrası olmalı.";
            if (type == RequestType.HealthReport && start < today.AddDays(-DaysBack)) return $"Sağlık raporu en fazla {DaysBack} gün geriye bildirilebilir.";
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
