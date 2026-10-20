using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Öğrencinin programa katılım dönemini bitirme ve yeniden başlatma kuralları. Hata varsa mesajı, yoksa null verir.
// İlişik kesme (Dismissed) Fakülte Yönetimi'nin karar kaydıdır: karar gerekçesi zorunludur. Sistem bu kararı kendisi
// vermez; devamsızlık uyarıları ve bildirimler yalnızca yol gösterir.
public static class ProgramPeriodRules
{
    public const int MaxReasonLength = 500;
    public static readonly ProgramEndKind[] SelectableEndKinds = { ProgramEndKind.Completed, ProgramEndKind.Left, ProgramEndKind.Dismissed };

    public static string? ValidateEnd(DateOnly start, DateOnly? end, ProgramEndKind? kind, string? reason, DateOnly today)
    {
        if (kind == null || !SelectableEndKinds.Contains(kind.Value)) return "Bitiş türünü seçin.";
        if (end == null) return "Bitiş tarihini girin.";
        if (end < start) return "Bitiş tarihi, başlangıçtan önce olamaz.";
        if (end > today) return "Bitiş tarihi ileri bir tarih olamaz.";
        if (kind == ProgramEndKind.Dismissed && string.IsNullOrWhiteSpace(reason)) return "İlişik kesmede karar gerekçesi zorunludur.";
        if (reason != null && reason.Trim().Length > MaxReasonLength) return $"Açıklama en fazla {MaxReasonLength} karakter olabilir.";
        return null;
    }

    // Yeniden katılım: yeni dönem, önceki dönemin bitişinden sonra başlar
    public static string? ValidateRestart(DateOnly lastEnd, DateOnly? start, DateOnly today)
    {
        if (start == null) return "Başlangıç tarihini girin.";
        if (start <= lastEnd) return "Yeni dönem, önceki dönemin bitişinden sonra başlamalı.";
        if (start > today) return "Başlangıç tarihi ileri bir tarih olamaz.";
        return null;
    }

    public static string EndKindName(ProgramEndKind? kind)
    {
        if (kind == ProgramEndKind.Completed) return "Tamamladı";
        if (kind == ProgramEndKind.Left) return "Ayrıldı";
        if (kind == ProgramEndKind.Dismissed) return "İlişik kesildi";
        return "";
    }
}
