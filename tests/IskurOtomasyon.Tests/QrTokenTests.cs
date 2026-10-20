using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// QR kodunun geçerliliği (QrToken): şimdiki ve bir önceki pencere geçerli, daha eskisi süresi dolmuş;
// imzası bozuk, başka anahtarla üretilmiş ya da başka birime değiştirilmiş kod geçersiz.
public class QrTokenTests
{
    private static readonly DateTime Now = new(2026, 10, 20, 7, 0, 10, DateTimeKind.Utc);
    private readonly QrToken _qr = new("deneme-anahtari-0123456789", 30);

    [Fact]
    public void Code_is_valid_in_its_window_and_the_next_one()
    {
        var token = _qr.Create(3, Now);
        Assert.Equal(QrTokenResult.Valid, _qr.Validate(token, Now, out var unitId, out _));
        Assert.Equal(3, unitId);
        Assert.Equal(QrTokenResult.Valid, _qr.Validate(token, Now.AddSeconds(30), out _, out _));     // bir sonraki pencere
        Assert.Equal(QrTokenResult.Expired, _qr.Validate(token, Now.AddSeconds(60), out _, out _));   // ekran görüntüsü işe yaramaz
    }

    [Fact]
    public void Tampered_or_foreign_codes_are_invalid()
    {
        var token = _qr.Create(3, Now);
        var otherUnit = "4" + token.Substring(1);                                  // birim numarası değiştirildi
        var otherKey = new QrToken("baska-anahtar-9876543210", 30).Create(3, Now);
        Assert.Equal(QrTokenResult.Invalid, _qr.Validate(otherUnit, Now, out _, out _));
        Assert.Equal(QrTokenResult.Invalid, _qr.Validate(otherKey, Now, out _, out _));
        Assert.Equal(QrTokenResult.Invalid, _qr.Validate("abc", Now, out _, out _));
        Assert.Equal(QrTokenResult.Invalid, _qr.Validate(_qr.Create(3, Now.AddMinutes(5)), Now, out _, out _));   // gelecekten
    }

    [Fact]
    public void Seconds_left_counts_down_to_the_next_window()
    {
        Assert.Equal(20, _qr.SecondsLeft(Now));   // 07:00:10 → 07:00:30
    }
}
