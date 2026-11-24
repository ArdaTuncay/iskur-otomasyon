using IskurOtomasyon.Data;
using IskurOtomasyon.Obis;
using Microsoft.Extensions.Configuration;

namespace IskurOtomasyon.Tests;

// Sahte OBİS ve giriş modu (24 Kasım): kişiler örnek listelerle aynı, şifre tek, mod ayardan seçilir.
public class ObisTests
{
    private static IConfiguration Config(params (string Key, string Value)[] values)
    {
        var data = new Dictionary<string, string?> { ["Setup:StaffLoginNo"] = "1001", ["Setup:StaffName"] = "Demo Personel", ["Setup:SamplePassword"] = "ornek1" };
        foreach (var value in values) data[value.Key] = value.Value;
        return new ConfigurationBuilder().AddInMemoryCollection(data).Build();
    }

    [Fact]
    public async Task Fake_obis_knows_sample_people_and_extra_people()
    {
        var obis = new FakeObisClient(Config());
        var elif = await obis.FindAsync("101");
        Assert.NotNull(elif);
        Assert.True(elif!.IsStudent);
        Assert.Equal("Elif Kaya", elif.FullName);
        Assert.Equal(SampleRoster.NationalId(101), elif.NationalId);
        Assert.Equal("Bilgisayar Mühendisliği", elif.DepartmentName);

        Assert.False((await obis.FindAsync("1001"))!.IsStudent);
        Assert.NotNull(await obis.FindAsync("2001"));      // örnek birim yetkilisi
        Assert.NotNull(await obis.FindAsync("121"));       // sistemde olmayan, eklenebilecek öğrenci
        Assert.NotNull(await obis.FindAsync("3001"));      // sistemde olmayan personel
        Assert.Null(await obis.FindAsync("999"));
    }

    [Fact]
    public async Task Fake_obis_checks_the_single_password()
    {
        var obis = new FakeObisClient(Config());
        Assert.True(await obis.CheckPasswordAsync("101", "ornek1"));     // ayrıca verilmezse örnek şifre
        Assert.False(await obis.CheckPasswordAsync("101", "yanlis"));
        Assert.False(await obis.CheckPasswordAsync("999", "ornek1"));    // OBİS'te olmayan numara

        var own = new FakeObisClient(Config(("Obis:FakePassword", "obis99")));
        Assert.True(await own.CheckPasswordAsync("1001", "obis99"));
        Assert.False(await own.CheckPasswordAsync("1001", "ornek1"));
    }

    [Fact]
    public void Auth_mode_comes_from_settings_and_picks_its_database()
    {
        Assert.False(AuthMode.From(Config()).IsObis);                    // ayar yoksa Kayıtlı
        Assert.Equal("DefaultConnection", AuthMode.From(Config(("Auth:Mode", "Local"))).ConnectionName);
        var obis = AuthMode.From(Config(("Auth:Mode", "Obis")));
        Assert.True(obis.IsObis);
        Assert.Equal("ObisConnection", obis.ConnectionName);
        Assert.Throws<InvalidOperationException>(() => AuthMode.From(Config(("Auth:Mode", "obis-yanlis"))));
    }
}
