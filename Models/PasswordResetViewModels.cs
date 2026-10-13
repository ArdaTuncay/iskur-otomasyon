namespace IskurOtomasyon.Models;

// "Şifremi unuttum" sayfası: hesap türü ve numara. Tablo değildir.
public class ForgotPasswordViewModel
{
    public UserRole Role { get; set; } = UserRole.Student;
    public string? LoginNo { get; set; }
    public bool Sent { get; set; }   // gönderildi mesajı (numara kayıtlı olsun olmasın aynı mesaj)
}

// "Yeni şifre" sayfası: e-postadaki bağlantının değeri ve iki kez yazılan yeni şifre. Tablo değildir.
public class ResetPasswordViewModel
{
    public string? Token { get; set; }
    public string? Password { get; set; }
    public string? PasswordRepeat { get; set; }
    public bool TokenValid { get; set; }
    public string? Error { get; set; }
}
