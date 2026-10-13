using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Öğrenci ekleme / düzenleme formunun kuralları (StudentFormRules) ve geçici şifre (TemporaryPassword).
public class StudentFormRulesTests
{
    [Fact]
    public void Valid_student_passes_with_or_without_email()
    {
        Assert.Null(StudentFormRules.Validate("Elif Kaya", "101", "ogrenci101@example.com", EducationType.First));
        Assert.Null(StudentFormRules.Validate("Elif Kaya", "101", "", EducationType.Second));
    }

    [Theory]
    [InlineData("", "101", null, "Ad soyad zorunludur.")]
    [InlineData("Elif Kaya", " ", null, "Öğrenci numarası zorunludur.")]
    [InlineData("Elif Kaya", "10a1", null, "Öğrenci numarası sadece rakamlardan oluşmalı (en fazla 20).")]
    [InlineData("Elif Kaya", "123456789012345678901", null, "Öğrenci numarası sadece rakamlardan oluşmalı (en fazla 20).")]
    [InlineData("Elif Kaya", "101", "elif-at-example", "E-posta adresi geçersiz.")]
    public void Invalid_fields_return_messages(string name, string loginNo, string? email, string expected)
    {
        Assert.Equal(expected, StudentFormRules.Validate(name, loginNo, email, EducationType.First));
    }

    [Fact]
    public void Unknown_education_type_is_rejected()
    {
        Assert.Equal("Öğrenim türünü seçin.", StudentFormRules.Validate("Elif Kaya", "101", null, (EducationType)7));
    }

    [Fact]
    public void Temporary_password_is_random_and_has_no_confusing_characters()
    {
        var first = TemporaryPassword.Create();
        var second = TemporaryPassword.Create();

        Assert.Equal(TemporaryPassword.Length, first.Length);
        Assert.NotEqual(first, second);
        Assert.DoesNotContain(first, c => "0O1lI".Contains(c));
    }
}
