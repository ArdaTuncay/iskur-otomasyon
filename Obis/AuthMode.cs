namespace IskurOtomasyon.Obis;

// Giriş modu (24 Kasım, kullanıcı isteği: iki sistem de hazır olsun). Ayar: "Auth:Mode" = "Local" (Kayıtlı: yerel şifre,
// geçici şifre, kayıt formu) ya da "Obis" (OBİS şifresi, kişi OBİS'ten getirilir). Her modun kendi veritabanı var:
// Local → ConnectionStrings:DefaultConnection, Obis → ConnectionStrings:ObisConnection. Uygulamaya tek örnek olarak eklenir;
// controller ve view'lar "OBİS'li modda mıyız" sorusunu buradan sorar.
public class AuthMode
{
    public bool IsObis { get; }

    public AuthMode(bool isObis)
    {
        IsObis = isObis;
    }

    public static AuthMode From(IConfiguration config)
    {
        var mode = config["Auth:Mode"] ?? "Local";
        if (mode != "Local" && mode != "Obis") throw new InvalidOperationException($"Auth:Mode \"{mode}\" geçersiz; \"Local\" ya da \"Obis\" olmalı.");
        return new AuthMode(mode == "Obis");
    }

    // Moda göre bağlantı dizesinin adı
    public string ConnectionName => IsObis ? "ObisConnection" : "DefaultConnection";
}
