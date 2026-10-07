namespace IskurOtomasyon.Models;

// Giriş formundan gelen bilgiler: hesap türü, numara ve şifre. Veritabanı tablosu değildir.
public class LoginViewModel
{
    public UserRole Role { get; set; } = UserRole.Student;
    public string? LoginNo { get; set; }
    public string? Password { get; set; }
}
