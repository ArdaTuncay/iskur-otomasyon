using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Ayarlar sayfasını doldurur: dönemler, mevcut ayarlar (WorkDayRules ile okunur), aktif dönemin tatilleri, son işlem kayıtları.
public class SettingsPageLoader
{
    private const int MaxAuditRows = 10;
    private readonly AppDbContext _db;

    public SettingsPageLoader(AppDbContext db)
    {
        _db = db;
    }

    // form: hata olduysa kullanıcının yazdığı değerler; null ise veritabanındaki değerler gösterilir
    public async Task<StaffSettingsViewModel> LoadAsync(SettingsForm? form = null)
    {
        var model = new StaffSettingsViewModel();
        var today = DateOnly.FromDateTime(DateTime.Now);
        var terms = await _db.Terms.OrderBy(t => t.StartDate).ToListAsync();
        model.Terms = terms.Where(t => SettingsRules.IsSelectableTerm(t, today)).ToList();
        model.ArchivedTerms = terms.Where(t => !SettingsRules.IsSelectableTerm(t, today)).OrderByDescending(t => t.StartDate).ToList();
        var activeTerm = terms.FirstOrDefault(t => t.IsActive);

        if (form == null)
        {
            var rules = new WorkDayRules(await _db.Settings.ToListAsync());
            form = new SettingsForm
            {
                TermId = activeTerm?.Id ?? 0,
                TermStart = activeTerm?.StartDate,
                TermEnd = activeTerm?.EndDate,
                MinDays = rules.MinDaysPerWeek,
                MaxDays = rules.MaxDaysPerWeek,
                WorkStart = rules.WorkStart,
                WorkEnd = rules.WorkEnd,
                QrSeconds = rules.QrRefreshSeconds,
                LateTolerance = rules.LateToleranceMinutes,
                HalfDaySplit = rules.HalfDaySplit,
                PlanOpenDay = rules.PlanOpenDay,
                PlanCloseDay = rules.PlanCloseDay,
                LeaveAllowance = rules.LeaveAllowanceDays,
                LeaveAllowanceShort = rules.LeaveAllowanceShortDays,
                LeaveLongMonths = rules.LeaveLongPeriodMonths,
                LeaveWarning = rules.LeaveWarningDays,
                AbsenceLimit = rules.AbsenceLimitDays,
                AbsenceWarning = rules.AbsenceWarningDays,
                ProgramMaxDays = rules.ProgramMaxDays,
                DailyWage = rules.DailyWage,
                MidtermStart = activeTerm?.MidtermStart,
                MidtermEnd = activeTerm?.MidtermEnd,
                FinalStart = activeTerm?.FinalStart,
                FinalEnd = activeTerm?.FinalEnd,
                EmailNotifications = rules.EmailNotifications,
                WorkDayReminders = rules.WorkDayReminders
            };
        }
        model.Form = form;

        // Sadece aktif dönemin tatilleri (her tatil bir döneme bağlıdır)
        var holidays = await _db.Holidays.Where(h => h.Term.IsActive).OrderBy(h => h.StartDate).ToListAsync();
        foreach (var holiday in holidays)
        {
            var isExempt = holiday.Kind == HolidayKind.Exemption;
            model.Holidays.Add(new HolidayRow
            {
                Id = holiday.Id,
                Name = holiday.Name,
                DateText = DateText.Range(holiday.StartDate, holiday.EndDate) + " " + holiday.EndDate.Year,
                KindLabel = isExempt ? "Muafiyet" : "Resmi tatil",
                ChipClass = isExempt ? "chip--warning" : ""
            });
        }

        // Son 10 işlem kaydı, en yeni üstte. Kullanıcısı olmayan kayıt "Sistem" olarak görünür.
        var logs = await _db.AuditLogs.Include(a => a.User)
            .OrderByDescending(a => a.CreatedAt).ThenByDescending(a => a.Id)
            .Take(MaxAuditRows)
            .ToListAsync();
        foreach (var log in logs)
        {
            model.AuditLogs.Add(new AuditRow
            {
                Title = log.Detail ?? log.Action,
                Meta = $"{log.User?.FullName ?? "Sistem"} · {log.CreatedAt.ToLocalTime():d MMMM · HH:mm}"
            });
        }
        return model;
    }
}
