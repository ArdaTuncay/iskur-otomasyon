using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Data;

// Bildirimler listesi: kullanıcının görebileceği devamsızlık bildirimleri, açıklar ve geçmiş ayrı.
// Danışman kendi bildirdiklerini, bölüm başkanı bölümünün bildirimlerini, Fakülte Yönetimi dekanlığa iletilmiş
// (ve iletildikten sonra kapatılmış) bildirimleri görür. Öğrenci kapsamı yine StudentScope'tan gelir.
public static class AbsenceReportLoader
{
    private const int MaxHistory = 20;

    public static async Task<NotificationsViewModel> LoadAsync(AppDbContext db, User user)
    {
        var visibleIds = StudentScope.Visible(db, user).Select(s => s.Id);
        var query = db.AbsenceReports.Where(r => visibleIds.Contains(r.StudentId));
        if (user.Role == UserRole.Advisor) query = query.Where(r => r.ReportedByUserId == user.Id);
        if (user.Role == UserRole.Staff) query = query.Where(r => r.ForwardedAt != null);

        var reports = await query
            .Include(r => r.Student.User).Include(r => r.Student.Department)
            .Include(r => r.ReportedByUser).Include(r => r.ForwardedByUser).Include(r => r.ClosedByUser)
            .OrderByDescending(r => r.CreatedAt).ToListAsync();

        var model = new NotificationsViewModel { Intro = IntroText(user.Role) };
        foreach (var report in reports)
        {
            var row = ToRow(report, user.Role);
            if (report.Status != ReportStatus.Closed) model.Open.Add(row);
            else if (model.History.Count < MaxHistory) model.History.Add(row);   // kapatılanların son 20'si
        }
        return model;
    }

    private static AbsenceReportRow ToRow(AbsenceReport report, UserRole role)
    {
        var (status, chip) = AbsenceReportRules.Status(report.Status);
        var row = new AbsenceReportRow
        {
            Id = report.Id, StudentId = report.StudentId, StudentName = report.Student.User.FullName,
            Department = report.Student.Department.Name, Dates = DateText.Range(report.StartDate, report.EndDate),
            Description = report.Description, Status = status, ChipClass = chip,
            CanForward = AbsenceReportRules.CanForward(role, report.Status),
            CanClose = AbsenceReportRules.CanClose(role, report.Status)
        };
        row.Trail.Add($"Bildirdi: {report.ReportedByUser.FullName} · {report.CreatedAt.ToLocalTime():d MMMM HH:mm}");
        if (report.ForwardedAt != null)
        {
            var note = report.ForwardNote == null ? "" : $" · {report.ForwardNote}";
            row.Trail.Add($"Dekanlığa iletti: {report.ForwardedByUser!.FullName} · {report.ForwardedAt.Value.ToLocalTime():d MMMM HH:mm}{note}");
        }
        if (report.ClosedAt != null)
        {
            row.Trail.Add($"Kapattı: {report.ClosedByUser!.FullName} · {report.ClosedAt.Value.ToLocalTime():d MMMM HH:mm} · {report.CloseNote}");
        }
        return row;
    }

    private static string IntroText(UserRole role)
    {
        if (role == UserRole.Advisor) return "Bildirdiğiniz devamsızlıklar ve birim yetkilisinde / dekanlıkta ne durumda oldukları.";
        if (role == UserRole.DepartmentHead) return "Sorumlu personelden gelen devamsızlık bildirimleri. İnceleyip dekanlığa iletebilir ya da kapatabilirsiniz.";
        return "Birim yetkililerinin dekanlığa ilettiği devamsızlık bildirimleri. İlişik kesme kararı öğrencinin Katılım durumu sayfasından kaydedilir.";
    }
}
