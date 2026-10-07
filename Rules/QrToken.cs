using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace IskurOtomasyon.Rules;

public enum QrTokenResult
{
    Valid,
    Expired,   // imza doğru ama süresi geçmiş
    Invalid    // biçim ya da imza hatalı
}

// QR'ın içindeki imzalı, süreli değer. Veritabanında saklanmaz, her seferinde hesaplanır.
// Biçim: "birimNo.pencereNo.imza". Pencere: zamanın 30 saniyelik (Settings'ten) dilimlere bölünmüş numarası.
// İmza: birim ve pencereden, sunucudaki gizli anahtarla hesaplanan HMAC. Anahtarı bilmeyen geçerli kod üretemez.
public class QrToken
{
    private readonly byte[] _key;
    private readonly int _windowSeconds;

    public QrToken(string signingKey, int windowSeconds)
    {
        _key = Encoding.UTF8.GetBytes(signingKey);
        _windowSeconds = windowSeconds;
    }

    public string Create(int unitId, DateTime utcNow)
    {
        var window = WindowOf(utcNow);
        return $"{unitId}.{window}.{Sign(unitId, window)}";
    }

    // Geçerli sayılan pencereler: şimdiki ve bir önceki (telefon açılırken pencere değişirse kod bozulmasın)
    public QrTokenResult Validate(string? token, DateTime utcNow, out int unitId, out long window)
    {
        unitId = 0;
        window = 0;
        var parts = (token ?? "").Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out unitId) || !long.TryParse(parts[1], out window))
        {
            return QrTokenResult.Invalid;
        }

        // İmza sabit sürede karşılaştırılır (karşılaştırma süresinden ipucu sızmasın)
        var expected = Encoding.UTF8.GetBytes(Sign(unitId, window));
        var given = Encoding.UTF8.GetBytes(parts[2]);
        if (!CryptographicOperations.FixedTimeEquals(expected, given)) return QrTokenResult.Invalid;

        var current = WindowOf(utcNow);
        if (window > current) return QrTokenResult.Invalid;
        if (window >= current - 1) return QrTokenResult.Valid;
        return QrTokenResult.Expired;
    }

    // Verilen UTC anın pencere numarası (veritabanından gelen zamanlar için de kullanılır)
    public long WindowOf(DateTime utc)
    {
        var seconds = new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToUnixTimeSeconds();
        return seconds / _windowSeconds;
    }

    // Şimdiki kodun yenilenmesine kalan saniye
    public int SecondsLeft(DateTime utcNow)
    {
        var seconds = new DateTimeOffset(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc)).ToUnixTimeSeconds();
        return (int)(_windowSeconds - seconds % _windowSeconds);
    }

    private string Sign(int unitId, long window)
    {
        var hash = HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes($"{unitId}.{window}"));
        return Base64Url.EncodeToString(hash);
    }
}
