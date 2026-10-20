using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Katılım dönemini bitirme/yeniden başlatma kuralları (ProgramPeriodRules) ve kişisel verinin maskelenmesi (PersonalDataRules).
public class ProgramAndPersonalDataTests
{
    private static readonly DateOnly Start = new(2026, 9, 21);
    private static readonly DateOnly Today = new(2026, 10, 20);

    [Fact]
    public void End_needs_kind_and_date_between_start_and_today()
    {
        Assert.Null(ProgramPeriodRules.ValidateEnd(Start, Today, ProgramEndKind.Completed, null, Today));
        Assert.Equal("Bitiş türünü seçin.", ProgramPeriodRules.ValidateEnd(Start, Today, null, null, Today));
        Assert.Equal("İlişik kesmede karar gerekçesi zorunludur.", ProgramPeriodRules.ValidateEnd(Start, Today, ProgramEndKind.Dismissed, " ", Today));
        Assert.Null(ProgramPeriodRules.ValidateEnd(Start, Today, ProgramEndKind.Dismissed, "Devamsızlık sınırı aşıldı, kurul kararı", Today));
        Assert.Equal("Bitiş tarihi, başlangıçtan önce olamaz.", ProgramPeriodRules.ValidateEnd(Start, Start.AddDays(-1), ProgramEndKind.Left, null, Today));
        Assert.Equal("Bitiş tarihi ileri bir tarih olamaz.", ProgramPeriodRules.ValidateEnd(Start, Today.AddDays(1), ProgramEndKind.Left, null, Today));
    }

    [Fact]
    public void Restart_must_begin_after_last_end()
    {
        Assert.Null(ProgramPeriodRules.ValidateRestart(Today.AddDays(-10), Today, Today));
        Assert.Equal("Yeni dönem, önceki dönemin bitişinden sonra başlamalı.", ProgramPeriodRules.ValidateRestart(Today, Today, Today));
        Assert.Equal("Başlangıç tarihi ileri bir tarih olamaz.", ProgramPeriodRules.ValidateRestart(Start, Today.AddDays(1), Today));
    }

    [Fact]
    public void National_id_and_iban_are_masked_except_last_four()
    {
        Assert.Equal("*******0146", PersonalDataRules.MaskNationalId("10000000146"));
        Assert.Equal("TR** **** **** **** **** **56 78", PersonalDataRules.MaskIban("TR420006100000000012345678"));
        Assert.Equal("—", PersonalDataRules.MaskNationalId(null));
    }
}
