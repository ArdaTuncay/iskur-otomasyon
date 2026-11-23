using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.DataProtection;

namespace IskurOtomasyon.Tests;

// Ayarlar doğrulaması (SettingsRules) ve "Şifremi unuttum" bağlantı değeri (PasswordResetToken).
public class SettingsAndTokenTests
{
    private static readonly DateOnly Today = new(2026, 10, 13);
    private static readonly Term ActiveTerm = new() { Id = 1, IsActive = true, StartDate = new(2026, 9, 21), EndDate = new(2027, 1, 31) };

    private static SettingsForm ValidForm() => new()
    {
        TermId = 1, TermStart = ActiveTerm.StartDate, TermEnd = ActiveTerm.EndDate, MinDays = 1, MaxDays = 3,
        WorkStart = new TimeOnly(9, 0), WorkEnd = new TimeOnly(16, 0), QrSeconds = 30, LateTolerance = 15,
        HalfDaySplit = new TimeOnly(12, 30), PlanOpenDay = 15, PlanCloseDay = 25, ProgramMaxDays = 140,
        LeaveAllowance = 10, LeaveAllowanceShort = 6, LeaveLongMonths = 4, LeaveWarning = 2, AbsenceLimit = 5, AbsenceWarning = 4, DailyWage = 1375
    };

    [Theory]
    [InlineData(0)]
    [InlineData(SettingsRules.MaxDailyWage + 1)]
    public void Daily_wage_must_be_in_range(int wage)
    {
        var form = ValidForm();
        form.DailyWage = wage;
        Assert.Equal("Günlük ücret 1 ile 100000 TL arasında olmalı.", SettingsRules.Validate(form, ActiveTerm, Today));
    }

    [Fact]
    public void Program_max_days_must_be_in_range()
    {
        var form = ValidForm();
        form.ProgramMaxDays = SettingsRules.MaxProgramDays + 1;
        Assert.Equal("İŞKUR boyunca en fazla gün 1 ile 365 arasında olmalı.", SettingsRules.Validate(form, ActiveTerm, Today));
    }

    [Fact]
    public void Warning_thresholds_must_be_below_the_limits()
    {
        var form = ValidForm();
        form.LeaveWarning = 6;   // kısa dönem hakkına (6) eşit
        Assert.Equal("İzin uyarısı (kalan gün) iki izin hakkından da küçük olmalı.", SettingsRules.Validate(form, ActiveTerm, Today));
        form = ValidForm();
        form.LeaveAllowanceShort = 11;   // uzun dönem hakkından (10) büyük
        Assert.Equal("Kısa dönem izin hakkı 1 ile uzun dönem hakkı arasında olmalı.", SettingsRules.Validate(form, ActiveTerm, Today));
        form = ValidForm();
        form.AbsenceWarning = 6;
        Assert.Equal("Devamsızlık uyarısı 1 ile devamsızlık sınırı arasında olmalı.", SettingsRules.Validate(form, ActiveTerm, Today));
    }

    [Fact]
    public void Valid_settings_pass()
    {
        Assert.Null(SettingsRules.Validate(ValidForm(), ActiveTerm, Today));
    }

    [Fact]
    public void Min_days_cannot_exceed_max_days()
    {
        var form = ValidForm();
        form.MinDays = 4;
        Assert.Equal("Haftalık en az gün, en fazla günden büyük olamaz.", SettingsRules.Validate(form, ActiveTerm, Today));
    }

    [Fact]
    public void Qr_seconds_must_be_an_allowed_option()
    {
        var form = ValidForm();
        form.QrSeconds = 20;
        Assert.NotNull(SettingsRules.Validate(form, ActiveTerm, Today));
    }

    [Fact]
    public void Half_day_split_must_be_inside_work_hours()
    {
        var form = ValidForm();
        form.HalfDaySplit = new TimeOnly(16, 30);
        Assert.Equal("Yarım gün ayrımı çalışma başlangıç ve bitiş saatinin arasında olmalı.", SettingsRules.Validate(form, ActiveTerm, Today));
    }

    [Fact]
    public void Plan_window_days_must_be_ordered_and_at_most_28()
    {
        var form = ValidForm();
        form.PlanOpenDay = 26;
        Assert.NotNull(SettingsRules.Validate(form, ActiveTerm, Today));
        form.PlanOpenDay = 15;
        form.PlanCloseDay = 30;
        Assert.NotNull(SettingsRules.Validate(form, ActiveTerm, Today));
    }

    [Fact]
    public void Exam_dates_come_in_pairs_inside_the_term()
    {
        var form = ValidForm();
        form.MidtermStart = new(2026, 11, 9);
        Assert.Equal("Vize başlangıç ve bitiş tarihini birlikte girin.", SettingsRules.Validate(form, ActiveTerm, Today));
        form.MidtermEnd = new(2026, 11, 13);
        Assert.Null(SettingsRules.Validate(form, ActiveTerm, Today));
        form.FinalStart = new(2027, 1, 25);
        form.FinalEnd = new(2027, 2, 5);
        Assert.Equal("Final tarihleri dönemin içinde olmalı.", SettingsRules.Validate(form, ActiveTerm, Today));
    }

    [Fact]
    public void Finished_inactive_term_cannot_be_selected()
    {
        var oldTerm = new Term { Id = 2, IsActive = false, StartDate = new(2026, 2, 16), EndDate = new(2026, 6, 12) };
        Assert.Equal("Seçilen dönem geçersiz.", SettingsRules.Validate(ValidForm(), oldTerm, Today));
        Assert.Equal("Seçilen dönem geçersiz.", SettingsRules.Validate(ValidForm(), null, Today));
    }

    [Fact]
    public void Holiday_dates_must_be_inside_the_active_term()
    {
        var inside = new HolidayForm { Name = "Cumhuriyet Bayramı", StartDate = new(2026, 10, 29), EndDate = new(2026, 10, 29) };
        var outside = new HolidayForm { Name = "Bahar tatili", StartDate = new(2027, 4, 1), EndDate = new(2027, 4, 2) };

        Assert.Null(SettingsRules.ValidateHoliday(inside, ActiveTerm));
        Assert.StartsWith("Tarihler aktif dönemin içinde olmalı", SettingsRules.ValidateHoliday(outside, ActiveTerm));
    }

    [Theory]
    [InlineData("abc", "abc", "Şifre en az 4 karakter olmalı.")]
    [InlineData("YeniSifre1", "Baska12345", "İki şifre aynı değil.")]
    [InlineData("YeniSifre1", "YeniSifre1", null)]
    [InlineData("1234", "1234", null)]
    public void New_password_needs_four_characters_typed_twice(string password, string repeat, string? expected)
    {
        Assert.Equal(expected, PasswordRules.ValidateNew(password, repeat));
    }

    [Fact]
    public void Reset_token_works_once_and_breaks_when_password_changes()
    {
        var tokens = new PasswordResetToken(new EphemeralDataProtectionProvider());
        var user = new User { Id = 7, PasswordHash = "AQAAAAIAAYagAAAAEhashhashhashhash-eski" };
        var token = tokens.Create(user);

        Assert.Equal(7, tokens.ReadUserId(token));
        Assert.True(tokens.IsValidFor(token, user));

        user.PasswordHash = "AQAAAAIAAYagAAAAEhashhashhashhash-yeni";   // şifre değişti
        Assert.False(tokens.IsValidFor(token, user));
        Assert.Null(tokens.ReadUserId("bozuk-deger"));
    }
}
