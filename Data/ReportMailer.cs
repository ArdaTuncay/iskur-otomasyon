using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Devamsızlık bildirimi e-postaları: yeni bildirim öğrencinin bölüm başkanına, dekanlığa iletilen bildirim Fakülte
// Yönetimi'ndeki herkese gider. Ayarlar'da "E-posta ile bildirim gönder" kapalıysa gönderilmez; liste her durumda Bildirimler'dedir.
public class ReportMailer
{
    private const string Signature = "\n\nİŞKUR Öğrenci Çalışma Takip Sistemi";
    private readonly AppDbContext _db;
    private readonly MailSender _mail;

    public ReportMailer(AppDbContext db, MailSender mail)
    {
        _db = db;
        _mail = mail;
    }

    public async Task NewReportAsync(AbsenceReport report, Student student, string advisorName)
    {
        var heads = await _db.Users.Where(u => u.Role == UserRole.DepartmentHead && u.DepartmentId == student.DepartmentId).ToListAsync();
        await SendAsync(heads, $"Devamsızlık bildirimi: {student.User.FullName}",
            $"{advisorName}, {student.User.FullName} için {DateText.Range(report.StartDate, report.EndDate)} tarihli devamsızlık bildirdi.\n\n{report.Description}\n\nBildirimler sayfasından inceleyebilirsiniz.");
    }

    public async Task ForwardedAsync(AbsenceReport report, string headName)
    {
        var staff = await _db.Users.Where(u => u.Role == UserRole.Staff).ToListAsync();
        var note = report.ForwardNote == null ? "" : $"\n\nBirim yetkilisinin notu: {report.ForwardNote}";
        await SendAsync(staff, $"Dekanlığa iletilen devamsızlık bildirimi: {report.Student.User.FullName}",
            $"{headName}, {report.Student.User.FullName} için {DateText.Range(report.StartDate, report.EndDate)} tarihli devamsızlık bildirimini dekanlığa iletti.\n\n{report.Description}{note}\n\nBildirimler sayfasından inceleyebilirsiniz.");
    }

    private async Task SendAsync(List<User> recipients, string subject, string body)
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        if (!rules.EmailNotifications) return;
        foreach (var user in recipients)
        {
            await _mail.SendAsync(user.Email, subject, $"Merhaba {user.FirstName},\n\n{body}{Signature}");
        }
    }
}
