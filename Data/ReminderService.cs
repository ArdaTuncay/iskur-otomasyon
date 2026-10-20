using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// "Çalışma günü hatırlatması (bir gün önce)". Uygulama açıkken arka planda çalışır (BackgroundService) ve 15 dakikada
// bir bakar: saat Mail:ReminderHour'u (17:00) geçtiyse ve bugün henüz gönderilmediyse, yarın onaylı günü olan
// öğrencilere e-posta yazar. Gönderildiği gün Settings'e yazılır; uygulama yeniden başlasa da aynı gün tekrar gitmez.
public class ReminderService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<ReminderService> _logger;

    public ReminderService(IServiceScopeFactory scopes, IConfiguration config, IWebHostEnvironment env, ILogger<ReminderService> logger)
    {
        _scopes = scopes;
        _config = config;
        _env = env;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(15));   // belirli aralıklarla uyanan zamanlayıcı
        do
        {
            // Hata uygulamayı durdurmasın: yazılır ve bir sonraki turda yeniden denenir
            try
            {
                await SendIfDueAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Çalışma günü hatırlatmaları gönderilemedi.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SendIfDueAsync()
    {
        var now = DateTime.Now;
        if (now.Hour < int.Parse(_config["Mail:ReminderHour"] ?? "17")) return;

        // DbContext kısa ömürlüdür (her istek için bir tane); arka plan servisi her turda kendi kapsamını açar
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var settings = await db.Settings.ToListAsync();
        var today = DateOnly.FromDateTime(now);
        var lastSent = settings.Single(s => s.Key == SettingKeys.LastReminderDate);
        if (lastSent.Value == today.ToString("yyyy-MM-dd")) return;

        var rules = new WorkDayRules(settings);
        var tomorrow = today.AddDays(1);
        var holiday = WorkDayRules.FindHoliday(tomorrow, await db.Holidays.ToListAsync());
        if (rules.EmailNotifications && rules.WorkDayReminders && holiday == null)
        {
            var planDays = await PlanDayQueries.Approved(db)
                .Include(d => d.MonthlyPlan.Student.User)
                .Include(d => d.Unit)
                .Where(d => d.WorkDate == tomorrow && d.MonthlyPlan.Student.NotifyReminder)
                .ToListAsync();

            var mail = new MailSender(_config, _env.ContentRootPath);
            foreach (var planDay in planDays)
            {
                var student = planDay.MonthlyPlan.Student;
                var (start, end) = PlanRules.Times(planDay.Shift, rules);   // yarım günde vardiyanın saatleri
                await mail.SendAsync(student.User.Email, "Yarın çalışma günün var",
                    $"Merhaba {student.User.FirstName},\n\n" +
                    $"Yarın ({tomorrow:d MMMM dddd}) {planDay.Unit.Name} biriminde çalışma günün var. " +
                    $"Çalışma saati {start:HH:mm}–{end:HH:mm}. Giriş ve çıkışta birimdeki QR kodu okutmayı unutma." +
                    "\n\nİŞKUR Öğrenci Çalışma Takip Sistemi");
            }
        }

        lastSent.Value = today.ToString("yyyy-MM-dd");
        await db.SaveChangesAsync();
    }
}
