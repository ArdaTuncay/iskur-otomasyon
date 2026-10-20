namespace IskurOtomasyon.Rules;

// Devam kaydı düzeltmesinin kuralları (Fakülte Yönetimi). Hata varsa mesajı, yoksa null verir.
// Neden zorunludur; giriş saati zorunlu, çıkış isteğe bağlı ama girişten sonra olmalı; gelecek gün düzeltilemez.
public static class CorrectionRules
{
    public const int MaxReasonLength = 500;

    public static string? Validate(DateOnly workDate, TimeOnly? checkIn, TimeOnly? checkOut, string? reason, DateOnly today)
    {
        if (workDate > today) return "Gelecek bir günün kaydı düzeltilemez.";
        if (checkIn == null) return "Giriş saatini girin.";
        if (checkOut != null && checkOut <= checkIn) return "Çıkış saati girişten sonra olmalı.";
        if (string.IsNullOrWhiteSpace(reason)) return "Düzeltme nedeni zorunludur.";
        if (reason.Trim().Length > MaxReasonLength) return $"Neden en fazla {MaxReasonLength} karakter olabilir.";
        return null;
    }
}
