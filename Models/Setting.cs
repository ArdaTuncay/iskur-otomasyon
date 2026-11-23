using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// Ayarlar anahtar-değer olarak tutulur (değer metin, okurken sayıya/saate çevrilir)
public class Setting
{
    [Key, MaxLength(50)]
    public string Key { get; set; } = string.Empty;

    [MaxLength(200)]
    public string Value { get; set; } = string.Empty;
}

// Anahtar adlarını tek yerde tutmak, yazım hatasını derleme sırasında yakalar
public static class SettingKeys
{
    public const string MinDaysPerWeek = "MinDaysPerWeek";
    public const string MaxDaysPerWeek = "MaxDaysPerWeek";
    public const string WorkStart = "WorkStart";
    public const string WorkEnd = "WorkEnd";
    public const string HalfDaySplit = "HalfDaySplit";               // öğleden önce / öğleden sonra ayrımı (12:30)
    public const string PlanOpenDay = "PlanOpenDay";                 // sonraki ayın planı her ayın bu gününden...
    public const string PlanCloseDay = "PlanCloseDay";               // ...bu gününe kadar girilir ve düzeltilir
    public const string QrRefreshSeconds = "QrRefreshSeconds";
    public const string LateToleranceMinutes = "LateToleranceMinutes";
    public const string LeaveAllowanceDays = "LeaveAllowanceDays";   // izin hakkı: katılım dönemi 4 ay ya da daha uzunsa (10)
    public const string LeaveAllowanceShortDays = "LeaveAllowanceShortDays";   // izin hakkı: dönem 4 aydan kısaysa (6; 19 Kasım)
    public const string LeaveLongPeriodMonths = "LeaveLongPeriodMonths";       // uzun dönem sınırı, ay (4)
    public const string LeaveWarningDays = "LeaveWarningDays";       // kalan hak bu sayıya inince uyarı (2)
    public const string AbsenceLimitDays = "AbsenceLimitDays";       // katılım dönemi başına devamsızlık sınırı (5)
    public const string AbsenceWarningDays = "AbsenceWarningDays";   // devamsızlık bu sayıya ulaşınca uyarı (4)
    public const string ProgramMaxDays = "ProgramMaxDays";             // İŞKUR boyunca en fazla çalışma günü (140; 19 Kasım)
    public const string DailyWage = "DailyWage";                     // tam gün (7 saat) ücreti, TL; ödeme listesi saate göre orantılar
    public const string EmailNotifications = "EmailNotifications";   // "true" / "false": e-posta ile bildirim gönder
    public const string WorkDayReminders = "WorkDayReminders";       // "true" / "false": bir gün önce hatırlatma
    public const string LastReminderDate = "LastReminderDate";       // hatırlatmaların en son gönderildiği gün (yyyy-MM-dd)
}
