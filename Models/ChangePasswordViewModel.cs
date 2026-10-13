namespace IskurOtomasyon.Models;

// "Şifre değiştir" formu: mevcut şifre ve iki kez yazılan yeni şifre. Tablo değildir.
public class ChangePasswordViewModel
{
    public string? CurrentPassword { get; set; }
    public string? NewPassword { get; set; }
    public string? NewPasswordRepeat { get; set; }

    public bool Saved { get; set; }        // değiştirildikten sonra bir kez gösterilen mesaj
    public string? Error { get; set; }
}
