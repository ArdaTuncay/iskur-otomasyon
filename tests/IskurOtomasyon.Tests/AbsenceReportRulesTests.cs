using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Devamsızlık bildirimi kuralları (AbsenceReportRules): bildirim formu, iletme ve kapatma yetkisi, kapatma notu.
public class AbsenceReportRulesTests
{
    private static readonly DateOnly Today = new(2026, 10, 20);

    [Fact]
    public void New_report_needs_past_range_and_description()
    {
        Assert.Null(AbsenceReportRules.ValidateNew(Today.AddDays(-7), Today, "Habersiz gelmiyor", Today));
        Assert.Equal("Bitiş tarihi başlangıçtan önce olamaz.", AbsenceReportRules.ValidateNew(Today, Today.AddDays(-1), "x", Today));
        Assert.Equal("Devamsızlık bugünden sonraki bir gün için bildirilemez.", AbsenceReportRules.ValidateNew(Today, Today.AddDays(1), "x", Today));
        Assert.Equal("Açıklama zorunludur.", AbsenceReportRules.ValidateNew(Today, Today, " ", Today));
    }

    [Theory]
    [InlineData(UserRole.DepartmentHead, ReportStatus.AtDepartmentHead, true, true)]
    [InlineData(UserRole.DepartmentHead, ReportStatus.AtDean, false, false)]
    [InlineData(UserRole.Staff, ReportStatus.AtDepartmentHead, false, false)]
    [InlineData(UserRole.Staff, ReportStatus.AtDean, false, true)]
    [InlineData(UserRole.Advisor, ReportStatus.AtDepartmentHead, false, false)]
    [InlineData(UserRole.Staff, ReportStatus.Closed, false, false)]
    public void Forward_and_close_follow_the_chain(UserRole role, ReportStatus status, bool canForward, bool canClose)
    {
        Assert.Equal(canForward, AbsenceReportRules.CanForward(role, status));
        Assert.Equal(canClose, AbsenceReportRules.CanClose(role, status));
    }

    [Fact]
    public void Closing_needs_a_note()
    {
        Assert.Equal("Kapatırken sonucu kısaca yazın.", AbsenceReportRules.ValidateNote(" ", required: true));
        Assert.Null(AbsenceReportRules.ValidateNote(null, required: false));
    }
}
