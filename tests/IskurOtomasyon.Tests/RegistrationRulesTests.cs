using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Kayıt formunun kuralları (RegistrationRules): T.C. ve IBAN kontrol haneleri, telefon biçimi, e-posta, kayıt yılı.
// Testlerdeki T.C. ve IBAN'lar kurallardan geçecek şekilde uydurulmuştur, gerçek kişilere ait değildir.
public class RegistrationRulesTests
{
    [Theory]
    [InlineData("10000000146", true)]
    [InlineData("12345678028", true)]
    [InlineData("12345678029", false)]   // son hane yanlış
    [InlineData("02345678028", false)]   // 0 ile başlayamaz
    [InlineData("1234567802", false)]    // 10 hane
    [InlineData("1234567802a", false)]
    public void National_id_check_digits(string id, bool valid)
    {
        Assert.Equal(valid, RegistrationRules.IsValidNationalId(id));
    }

    [Theory]
    [InlineData("TR42 0006 1000 0000 0012 3456 78", true)]
    [InlineData("tr270001000000000087654321", true)]
    [InlineData("TR430006100000000012345678", false)]   // kontrol hanesi yanlış
    [InlineData("DE42000610000000001234567", false)]
    [InlineData("TR42000610000000001234567", false)]    // 25 karakter
    public void Iban_is_normalized_and_checked(string iban, bool valid)
    {
        Assert.Equal(valid, RegistrationRules.IsValidIban(RegistrationRules.NormalizeIban(iban)));
    }

    [Theory]
    [InlineData("0532 123 45 67", "05321234567")]
    [InlineData("+90 532 123 45 67", "05321234567")]
    [InlineData("532 123 45 67", "05321234567")]
    public void Phone_is_normalized(string input, string expected)
    {
        Assert.Equal(expected, RegistrationRules.NormalizePhone(input));
        Assert.True(RegistrationRules.IsValidPhone(expected));
    }

    [Fact]
    public void Staff_form_allows_blanks_but_checks_filled_fields()
    {
        Assert.Null(RegistrationRules.ValidateOptional(null, "", " ", null, 2026));
        Assert.Equal("T.C. kimlik numarası geçersiz.", RegistrationRules.ValidateOptional("123", null, null, null, 2026));
        Assert.Equal("Cep telefonu geçersiz (05XX XXX XX XX).", RegistrationRules.ValidateOptional(null, null, "123", null, 2026));
    }

    [Fact]
    public void Iban_and_phone_are_shown_in_groups()
    {
        Assert.Equal("TR42 0006 1000 0000 0012 3456 78", RegistrationRules.FormatIban("TR420006100000000012345678"));
        Assert.Equal("0555 000 00 01", RegistrationRules.FormatPhone("05550000001"));
        Assert.Equal("—", RegistrationRules.FormatIban(null));
    }

    [Fact]
    public void Full_form_messages()
    {
        const string iban = "TR420006100000000012345678";
        Assert.Null(RegistrationRules.Validate("10000000146", iban, "0532 123 45 67", "elif@example.com", 2023, 2026));
        Assert.Equal("T.C. kimlik numarası geçersiz.", RegistrationRules.Validate("10000000147", iban, "05321234567", "e@x.com", 2023, 2026));
        Assert.Equal("IBAN geçersiz (TR ile başlayan 26 karakter).", RegistrationRules.Validate("10000000146", "TR00", "05321234567", "e@x.com", 2023, 2026));
        Assert.Equal("Cep telefonu geçersiz (05XX XXX XX XX).", RegistrationRules.Validate("10000000146", iban, "0212 123 45 67", "e@x.com", 2023, 2026));
        Assert.Equal("E-posta zorunludur.", RegistrationRules.Validate("10000000146", iban, "05321234567", " ", 2023, 2026));
        Assert.Equal("Kayıt yılı 1990 ile 2026 arasında olmalı.", RegistrationRules.Validate("10000000146", iban, "05321234567", "e@x.com", 2027, 2026));
        Assert.Equal("Kayıt yılı 1990 ile 2026 arasında olmalı.", RegistrationRules.Validate("10000000146", iban, "05321234567", "e@x.com", null, 2026));
    }
}
