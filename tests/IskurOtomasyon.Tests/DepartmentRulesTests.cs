using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Bölüm adı kuralları (DepartmentRules): ad zorunlu, en fazla 100 karakter, başka bölümle aynı olamaz (büyük/küçük harf farkı sayılmaz).
public class DepartmentRulesTests
{
    private static readonly string[] Existing = { "Bilgisayar Mühendisliği", "Makine Mühendisliği" };

    [Fact]
    public void New_name_passes()
    {
        Assert.Null(DepartmentRules.Validate("İnşaat Mühendisliği", Existing));
    }

    [Theory]
    [InlineData("", "Bölüm adı boş olamaz.")]
    [InlineData("Bilgisayar Mühendisliği", "Bu adla bir bölüm zaten var.")]
    [InlineData("BİLGİSAYAR MÜHENDİSLİĞİ", "Bu adla bir bölüm zaten var.")]
    public void Invalid_names_return_messages(string name, string expected)
    {
        Assert.Equal(expected, DepartmentRules.Validate(name, Existing));
    }

    [Fact]
    public void Name_longer_than_100_is_rejected()
    {
        Assert.Equal("Bölüm adı en fazla 100 karakter olabilir.", DepartmentRules.Validate(new string('a', 101), Existing));
    }
}
