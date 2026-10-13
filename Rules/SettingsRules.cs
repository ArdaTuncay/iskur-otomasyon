using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Ayarlar sayfasında kaydetmeden önce sunucuda yapılan kontroller. Hata varsa mesajı, yoksa null verir.
public static class SettingsRules
{
    public const int MinDaysLimit = 1;
    public const int MaxDaysLimit = 5;
    public static readonly int[] QrSecondOptions = { 15, 30, 60 };
    public static readonly int[] ToleranceOptions = { 5, 15, 30 };

    // Aktif dönem seçicide görünen dönemler: şu anki aktif dönem ve bitmemiş dönemler.
    // Bitmiş (aktif olmayan) dönemler "Geçmiş dönemler (arşiv)" listesindedir.
    public static bool IsSelectableTerm(Term term, DateOnly today)
    {
        return term.IsActive || term.EndDate >= today;
    }

    // selectedTerm: formda seçilen dönem (yoksa null)
    public static string? Validate(SettingsForm form, Term? selectedTerm, DateOnly today)
    {
        if (selectedTerm == null || !IsSelectableTerm(selectedTerm, today)) return "Seçilen dönem geçersiz.";
        if (form.MinDays < MinDaysLimit || form.MinDays > MaxDaysLimit || form.MaxDays < MinDaysLimit || form.MaxDays > MaxDaysLimit)
        {
            return $"Haftalık gün sayısı {MinDaysLimit} ile {MaxDaysLimit} arasında olmalı.";
        }
        if (form.MinDays > form.MaxDays) return "Haftalık en az gün, en fazla günden büyük olamaz.";
        if (form.WorkStart == null || form.WorkEnd == null) return "Çalışma başlangıç ve bitiş saatini girin.";
        if (form.WorkStart >= form.WorkEnd) return "Çalışma başlangıç saati bitiş saatinden önce olmalı.";
        if (!QrSecondOptions.Contains(form.QrSeconds)) return "QR yenileme süresi 15, 30 ya da 60 saniye olabilir.";
        if (!ToleranceOptions.Contains(form.LateTolerance)) return "Geç giriş toleransı 5, 15 ya da 30 dakika olabilir.";
        if (form.TermStart == null || form.TermEnd == null) return "Dönem başlangıç ve bitiş tarihini girin.";
        if (form.TermStart >= form.TermEnd) return "Dönem başlangıcı bitişten önce olmalı.";
        return null;
    }

    // activeTerm: tatil aktif döneme eklenir, tarihleri de o dönemin içinde olmalı
    public static string? ValidateHoliday(HolidayForm form, Term activeTerm)
    {
        if (string.IsNullOrWhiteSpace(form.Name)) return "Tatil ya da muafiyet adı zorunludur.";
        if (form.Name.Trim().Length > 100) return "Ad en fazla 100 karakter olabilir.";
        if (form.StartDate == null || form.EndDate == null) return "Başlangıç ve bitiş tarihini girin.";
        if (form.EndDate < form.StartDate) return "Bitiş tarihi başlangıçtan önce olamaz.";
        if (form.StartDate < activeTerm.StartDate || form.EndDate > activeTerm.EndDate)
        {
            return $"Tarihler aktif dönemin içinde olmalı ({DateText.Range(activeTerm.StartDate, activeTerm.EndDate)} {activeTerm.EndDate.Year}).";
        }
        if (!Enum.IsDefined(form.Kind)) return "Tür geçersiz.";
        return null;
    }
}
