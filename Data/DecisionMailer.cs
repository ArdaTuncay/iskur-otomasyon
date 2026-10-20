using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Onaylar'daki onay ya da ret kararından sonra öğrenciye e-posta yazar ("Onay sonucu bildirimi").
// Ayarlar'da "E-posta ile bildirim gönder" ve öğrencinin Profil'deki anahtarı açıksa gönderilir. Geri al için mail yok.
public class DecisionMailer
{
    private const string Signature = "\n\nİŞKUR Öğrenci Çalışma Takip Sistemi";
    private readonly AppDbContext _db;
    private readonly MailSender _mail;

    public DecisionMailer(AppDbContext db, MailSender mail)
    {
        _db = db;
        _mail = mail;
    }

    public async Task SendAsync(string kind, List<int> ids, string decision)
    {
        if (decision != "approve" && decision != "reject") return;
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        if (!rules.EmailNotifications) return;

        var result = decision == "approve" ? "onaylandı" : "reddedildi";
        if (kind == "plan")
        {
            var plans = await _db.MonthlyPlans.Include(p => p.Student).ThenInclude(st => st.User)
                .Where(p => ids.Contains(p.Id)).ToListAsync();
            foreach (var plan in plans)
            {
                if (!plan.Student.NotifyDecision) continue;
                var month = new DateOnly(plan.Year, plan.Month, 1).ToString("MMMM yyyy");
                var reason = plan.RejectReason == null ? "" : $" Gerekçe: {plan.RejectReason}. Planını düzeltip yeniden gönderebilirsin.";
                await _mail.SendAsync(plan.Student.User.Email, $"{month} çalışma planın {result}",
                    $"Merhaba {plan.Student.User.FirstName},\n\n{month} çalışma planın {result}.{reason}{Signature}");
            }
        }
        else
        {
            var requests = await _db.AbsenceRequests.Include(r => r.Student).ThenInclude(st => st.User)
                .Where(r => ids.Contains(r.Id)).ToListAsync();
            foreach (var request in requests)
            {
                if (!request.Student.NotifyDecision) continue;
                var type = request.Type == RequestType.Leave ? "İzin" : "Mazeret";
                var dates = DateText.Range(request.StartDate, request.EndDate);
                await _mail.SendAsync(request.Student.User.Email, $"{type} talebin {result}",
                    $"Merhaba {request.Student.User.FirstName},\n\n{dates} tarihli {type.ToLower()} talebin {result}.{Signature}");
            }
        }
    }
}
