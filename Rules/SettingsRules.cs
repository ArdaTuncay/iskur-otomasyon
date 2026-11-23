using IskurOtomasyon.Models;

namespace IskurOtomasyon.Rules;

// Ayarlar sayfasında kaydetmeden önce sunucuda yapılan kontroller. Hata varsa mesajı, yoksa null verir.
public static class SettingsRules
{
    public const int MinDaysLimit = 1;
    public const int MaxDaysLimit = 5;
    public static readonly int[] QrSecondOptions = { 15, 30, 60 };
    public static readonly int[] ToleranceOptions = { 5, 15, 30 };
    public const int LastPlanDay = 28;   // her ayda olan son gün (Şubat), plan girme günleri 1–28 arası
    public const int MaxLimitDays = 60;  // izin hakkı ve devamsızlık sınırı için üst sınır (yazım hatasını yakalamak için)
    public const int MaxDailyWage = 100000;   // günlük ücret üst sınırı, TL (yazım hatasını yakalamak için)
    public const int MaxProgramDays = 365;    // İŞKUR boyunca en fazla gün için üst sınır (yazım hatasını yakalamak için)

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
        if (form.HalfDaySplit == null || form.HalfDaySplit <= form.WorkStart || form.HalfDaySplit >= form.WorkEnd)
        {
            return "Yarım gün ayrımı çalışma başlangıç ve bitiş saatinin arasında olmalı.";
        }
        if (form.PlanOpenDay < 1 || form.PlanCloseDay > LastPlanDay || form.PlanOpenDay > form.PlanCloseDay)
        {
            return $"Plan girme günleri 1 ile {LastPlanDay} arasında olmalı, başlangıç bitişten sonra olamaz.";
        }
        if (form.LeaveAllowance < 1 || form.LeaveAllowance > MaxLimitDays || form.AbsenceLimit < 1 || form.AbsenceLimit > MaxLimitDays)
        {
            return $"İzin hakkı ve devamsızlık sınırı 1 ile {MaxLimitDays} gün arasında olmalı.";
        }
        if (form.LeaveAllowanceShort < 1 || form.LeaveAllowanceShort > form.LeaveAllowance) return "Kısa dönem izin hakkı 1 ile uzun dönem hakkı arasında olmalı.";
        if (form.LeaveLongMonths < 1 || form.LeaveLongMonths > 12) return "Uzun dönem sınırı 1 ile 12 ay arasında olmalı.";
        if (form.LeaveWarning < 0 || form.LeaveWarning >= form.LeaveAllowanceShort) return "İzin uyarısı (kalan gün) iki izin hakkından da küçük olmalı.";
        if (form.AbsenceWarning < 1 || form.AbsenceWarning > form.AbsenceLimit) return "Devamsızlık uyarısı 1 ile devamsızlık sınırı arasında olmalı.";
        if (form.ProgramMaxDays < 1 || form.ProgramMaxDays > MaxProgramDays) return $"İŞKUR boyunca en fazla gün 1 ile {MaxProgramDays} arasında olmalı.";
        if (form.DailyWage < 1 || form.DailyWage > MaxDailyWage) return $"Günlük ücret 1 ile {MaxDailyWage} TL arasında olmalı.";
        return ValidateExam("Vize", form.MidtermStart, form.MidtermEnd, form) ?? ValidateExam("Final", form.FinalStart, form.FinalEnd, form);
    }

    // Sınav tarihleri ya ikisi birden boş ya ikisi birden dolu olur ve dönemin içinde kalır
    private static string? ValidateExam(string name, DateOnly? start, DateOnly? end, SettingsForm form)
    {
        if (start == null && end == null) return null;
        if (start == null || end == null) return $"{name} başlangıç ve bitiş tarihini birlikte girin.";
        if (end < start) return $"{name} bitişi başlangıçtan önce olamaz.";
        if (start < form.TermStart || end > form.TermEnd) return $"{name} tarihleri dönemin içinde olmalı.";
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
