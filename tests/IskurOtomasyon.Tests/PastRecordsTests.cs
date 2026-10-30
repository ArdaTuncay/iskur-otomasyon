using IskurOtomasyon.Data;

namespace IskurOtomasyon.Tests;

// Geçmiş ay ve yılların kayıtları (gereksinim §2.4): Devam kayıtlarındaki ay seçicinin adresten okunması.
public class PastRecordsTests
{
    private static readonly List<DateOnly> Months = new() { new(2026, 10, 1), new(2025, 11, 1) };

    [Fact]
    public void Month_in_the_list_is_selected_including_past_years()
    {
        Assert.Equal(new DateOnly(2025, 11, 1), AttendanceDays.ParseMonth("2025-11", Months));
        Assert.Equal(new DateOnly(2026, 10, 1), AttendanceDays.ParseMonth("2026-10", Months));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("2026-09")]      // onaylı planı olmayan ay
    [InlineData("2026-13")]
    [InlineData("ekim")]
    public void Unknown_or_invalid_month_means_no_selection(string? text)
    {
        Assert.Null(AttendanceDays.ParseMonth(text, Months));
    }

    [Fact]
    public void Shift_hours_text_uses_settings()
    {
        Assert.Equal("Tam gün 09:00–16:00 · öğleden önce 09:00–12:30 · öğleden sonra 12:30–16:00",
            WorkDayRulesTests.DefaultRules().ShiftHoursText);
    }
}
