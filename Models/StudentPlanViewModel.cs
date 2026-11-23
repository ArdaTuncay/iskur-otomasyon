namespace IskurOtomasyon.Models;

// Öğrencinin aylık plan sayfası (Günlerim): takvim günleri, plan durumu ve özet. Controller doldurur, view gösterir.
public class StudentPlanViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthTitle { get; set; } = "";     // "Kasım 2026"
    public bool IsNextMonth { get; set; }            // segment: "Bu ay" / "Gelecek ay"
    public bool IsPastMonth { get; set; }            // segment: "Geçmiş" (salt okunur takvim, StudentPlanHistoryController)
    public bool CanEdit { get; set; }                // sonraki ay ve plan girme dönemi açık
    public string WindowText { get; set; } = "";     // "Plan girme dönemi: her ayın 15–25'i"
    public string WorkHours { get; set; } = "";      // "09:00–16:00 · yarım gün 09:00–12:30 / 12:30–16:00"
    public string ProgramDaysLeft { get; set; } = ""; // İŞKUR boyunca 140 gün: "kalan 120 / 140 gün" (19 Kasım)
    public int MinDays { get; set; }
    public int MaxDays { get; set; }

    public List<PlanCalendarDay> Days { get; set; } = new();
    public ApprovalStatus? Status { get; set; }      // plan yoksa boş
    public string? RejectReason { get; set; }
    public string? StudentNote { get; set; }

    // Onaylı planda izin (19 Kasım): günlere dokunulur, seçilen günün kartı takvimin altında açılır
    public bool CanPickLeaveDay { get; set; }
    public DateOnly Today { get; set; }
    public LeaveDayCard? DayCard { get; set; }
    public string? LeaveMessage { get; set; }
    public string? LeaveError { get; set; }

    public bool Saved { get; set; }
    public string? ErrorMessage { get; set; }

    // Özet: seçili gün (yarım gün 0,5) ve saat
    public decimal SelectedWeight => Days.Where(d => d.Shift != null).Sum(d => d.Shift == WorkShift.Full ? 1m : 0.5m);
}

// Geçmiş planlar listesinde bir ay (Çalışma Planı > Geçmiş)
public class PlanHistoryRow
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string Title { get; set; } = "";          // "Ekim 2026"
    public string Summary { get; set; } = "";        // "8 gün · 52,5 saat"
    public string StatusLabel { get; set; } = "";
    public string ChipClass { get; set; } = "";
}

// Takvimdeki bir iş günü. Status takvim rengini belirler; Shift öğrencinin seçimi (yoksa boş).
public class PlanCalendarDay
{
    public DateOnly Date { get; set; }
    public PlanDayStatus Status { get; set; }
    public WorkShift? Shift { get; set; }
    public string? HolidayName { get; set; }
    public bool IsExamDay { get; set; }
    public bool IsLeave { get; set; }              // öğrenci bu gün izinli (19 Kasım; takvimde "İzinli")

    // Hangi vardiyalar dersle çakışıyor (sarı gün; seçilirse açıklama gerekir)
    public bool FullConflict { get; set; }
    public bool MorningConflict { get; set; }
    public bool AfternoonConflict { get; set; }
    public string LessonText { get; set; } = "";
}

// Takvim rengi: yeşil uygun/seçili, kırmızı tatil/uygun değil, sarı dersli, gri belirlenmemiş/dönem dışı
public enum PlanDayStatus
{
    Open,         // yeşil: seçilebilir
    LessonDay,    // sarı: dersi var, seçilirse açıklama gerekir
    Holiday,      // kırmızı: resmî tatil / muafiyet
    QuotaFull,    // kırmızı: birim kontenjanı dolu
    OutOfTerm,    // gri: aktif dönemin dışında
    Past          // gri: geçmiş ya da bugünkü gün (plana eklenemez, mevcut seçim değişmez)
}
