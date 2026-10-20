using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Öğrencinin programa katılım dönemini bitirme ve yeniden başlatma kuralları. Hata varsa mesajı, yoksa null verir.
// İlişik kesme (Dismissed) kararı Aşama E'de bu forma eklenir; şimdilik Tamamladı ve Ayrıldı seçilebilir.
public static class ProgramPeriodRules
{
    public static readonly ProgramEndKind[] SelectableEndKinds = { ProgramEndKind.Completed, ProgramEndKind.Left };

    public static string? ValidateEnd(DateOnly start, DateOnly? end, ProgramEndKind? kind, DateOnly today)
    {
        if (kind == null || !SelectableEndKinds.Contains(kind.Value)) return "Bitiş türünü seçin.";
        if (end == null) return "Bitiş tarihini girin.";
        if (end < start) return "Bitiş tarihi, başlangıçtan önce olamaz.";
        if (end > today) return "Bitiş tarihi ileri bir tarih olamaz.";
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
