using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// Öğrenci numarası ile personel sicil numarası çakışabileceği için benzersizlik (Role, LoginNo) ikilisinde
[Index(nameof(Role), nameof(LoginNo), IsUnique = true)]
public class User
{
    public int Id { get; set; }
    public UserRole Role { get; set; }

    // Öğrenci numarası veya sicil numarası (giriş ekranındaki numara)
    [MaxLength(20)]
    public string LoginNo { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }
}
