using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Personel hesabı formunun kuralları (UserFormRules): zorunlu alanlar, sicil numarası, e-posta, rol ve bölüm.
public class UserFormRulesTests
{
    [Fact]
    public void Valid_personnel_pass()
    {
        Assert.Null(UserFormRules.Validate("Ahmet Demir", "2001", "ahmet@example.com", UserRole.DepartmentHead, 1));
        Assert.Null(UserFormRules.Validate("Ayşe Şahin", "2002", "", UserRole.Advisor, 1));
        Assert.Null(UserFormRules.Validate("Fakülte Sekreteri", "1002", null, UserRole.Staff, 0));   // bölüm gerekmez
    }

    [Theory]
    [InlineData("", "2001", null, "Ad soyad zorunludur.")]
    [InlineData("Ahmet Demir", "", null, "Sicil numarası zorunludur.")]
    [InlineData("Ahmet Demir", "20a1", null, "Sicil numarası sadece rakamlardan oluşmalı (en fazla 20).")]
    [InlineData("Ahmet Demir", "2001", "ahmet-at-example", "E-posta adresi geçersiz.")]
    public void Invalid_fields_return_messages(string name, string loginNo, string? email, string expected)
    {
        Assert.Equal(expected, UserFormRules.Validate(name, loginNo, email, UserRole.Advisor, 1));
    }

    [Fact]
    public void Department_is_required_for_head_and_advisor()
    {
        Assert.Equal("Birim yetkilisi ve sorumlu personel için bölümü seçin.", UserFormRules.Validate("Ahmet Demir", "2001", null, UserRole.DepartmentHead, 0));
        Assert.Equal("Birim yetkilisi ve sorumlu personel için bölümü seçin.", UserFormRules.Validate("Ayşe Şahin", "2002", null, UserRole.Advisor, 0));
    }

    [Fact]
    public void Student_role_cannot_be_given_from_personnel_form()
    {
        Assert.Equal("Rolü seçin.", UserFormRules.Validate("Ahmet Demir", "2001", null, UserRole.Student, 1));
        Assert.Equal("Rolü seçin.", UserFormRules.Validate("Ahmet Demir", "2001", null, (UserRole)9, 1));
    }

    [Fact]
    public void Role_names_are_turkish()
    {
        Assert.Equal("Fakülte Yönetimi", UserFormRules.RoleName(UserRole.Staff));
        Assert.Equal("Birim Yetkilisi", UserFormRules.RoleName(UserRole.DepartmentHead));
        Assert.Equal("Sorumlu Personel", UserFormRules.RoleName(UserRole.Advisor));
    }
}
