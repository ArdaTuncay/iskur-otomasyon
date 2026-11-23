namespace IskurOtomasyon.Models;

// Personel Ayarlar sayfasının göstereceği veriler ve iki form (ayarlar, yeni tatil). Tablo değildir.
public class StaffSettingsViewModel
{
    public SettingsForm Form { get; set; } = new();
    public HolidayForm NewHoliday { get; set; } = new();
    public bool HolidayFormOpen { get; set; }      // tatil formunda hata varsa açık kalır

    public List<Term> Terms { get; set; } = new();          // aktif dönem seçici: aktif ve bitmemiş dönemler
    public List<Term> ArchivedTerms { get; set; } = new();  // bitmiş, aktif olmayan dönemler
    public List<HolidayRow> Holidays { get; set; } = new();
    public List<AuditRow> AuditLogs { get; set; } = new();

    public bool Saved { get; set; }
    public string? Error { get; set; }
    public string? HolidayError { get; set; }
}

// "Ayarları kaydet" ile gelen alanlar (dönem tarihleri + çalışma kuralları)
public class SettingsForm
{
    public int TermId { get; set; }                 // seçicide seçili dönem; tarihler bu döneme yazılır
    public DateOnly? TermStart { get; set; }
    public DateOnly? TermEnd { get; set; }
    public int MinDays { get; set; }
    public int MaxDays { get; set; }
    public TimeOnly? WorkStart { get; set; }
    public TimeOnly? WorkEnd { get; set; }
    public int QrSeconds { get; set; }
    public int LateTolerance { get; set; }
    public TimeOnly? HalfDaySplit { get; set; }     // öğleden önce / öğleden sonra ayrımı (12:30)
    public int PlanOpenDay { get; set; }            // sonraki ayın planı ayın bu gününden...
    public int PlanCloseDay { get; set; }           // ...bu gününe kadar girilir

    // İzin hakkı ve devamsızlık sınırı (katılım dönemi başına) ile uyarı eşikleri
    public int LeaveAllowance { get; set; }         // katılım dönemi uzunsa (10)
    public int LeaveAllowanceShort { get; set; }    // kısaysa (6)
    public int LeaveLongMonths { get; set; }        // uzun dönem sınırı, ay (4)
    public int LeaveWarning { get; set; }           // kalan hak bu sayıya inince uyarı
    public int AbsenceLimit { get; set; }
    public int AbsenceWarning { get; set; }         // devamsızlık bu sayıya ulaşınca uyarı
    public int ProgramMaxDays { get; set; }         // İŞKUR boyunca en fazla çalışma günü (140)
    public int DailyWage { get; set; }              // tam gün ücreti, TL (ödeme listesindeki tutar için)

    // Seçili dönemin sınav tarihleri (boş bırakılabilir; ikisi birlikte girilir)
    public DateOnly? MidtermStart { get; set; }
    public DateOnly? MidtermEnd { get; set; }
    public DateOnly? FinalStart { get; set; }
    public DateOnly? FinalEnd { get; set; }

    // Bildirimler kartındaki anahtarlar (işaretsiz kutu forma hiç gönderilmez, o zaman false kalır)
    public bool EmailNotifications { get; set; }
    public bool WorkDayReminders { get; set; }
}

// "Tatil / muafiyet günü ekle" formu
public class HolidayForm
{
    public string? Name { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public HolidayKind Kind { get; set; } = HolidayKind.OfficialHoliday;
}

public class HolidayRow
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string DateText { get; set; } = "";
    public string KindLabel { get; set; } = "";     // "Resmi tatil" ya da "Muafiyet"
    public string ChipClass { get; set; } = "";
}

// "İşlem kayıtları" satırı: "{işlem}" ve "{kullanıcı} · {tarih saat}"
public class AuditRow
{
    public string Title { get; set; } = "";
    public string Meta { get; set; } = "";
}
