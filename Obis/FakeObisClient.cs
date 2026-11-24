namespace IskurOtomasyon.Obis;

// Sahte OBİS (gerçek API gelene kadar; geliştirme ve sunum): kişiler FakeObisPeople'dan gelir, herkesin şifresi aynıdır
// (Obis:FakePassword; yoksa örnek öğrencilerin şifresi Setup:SamplePassword; repoya yazılmaz). Gerçek API'nin yerine geçer, uygulamanın geri kalanı farkı bilmez.
public class FakeObisClient : IObisClient
{
    private readonly List<ObisPerson> _people;
    private readonly string _password;

    public FakeObisClient(IConfiguration config)
    {
        _people = FakeObisPeople.All(config);
        _password = config["Obis:FakePassword"] ?? config["Setup:SamplePassword"] ?? "";   // ayrıca verilmezse örnek şifre
    }

    public Task<bool> CheckPasswordAsync(string loginNo, string password)
    {
        var known = _people.Any(p => p.LoginNo == loginNo);
        var ok = known && _password.Length >= 4 && password == _password;
        return Task.FromResult(ok);
    }

    public Task<ObisPerson?> FindAsync(string loginNo)
    {
        return Task.FromResult(_people.FirstOrDefault(p => p.LoginNo == loginNo));
    }
}
