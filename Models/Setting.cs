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
    public const string QrRefreshSeconds = "QrRefreshSeconds";
    public const string LateToleranceMinutes = "LateToleranceMinutes";
    public const string EmailNotifications = "EmailNotifications";   // "true" / "false": e-posta ile bildirim gönder
    public const string WorkDayReminders = "WorkDayReminders";       // "true" / "false": bir gün önce hatırlatma
    public const string LastReminderDate = "LastReminderDate";       // hatırlatmaların en son gönderildiği gün (yyyy-MM-dd)
}
