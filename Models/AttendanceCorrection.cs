using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// Yetkilinin devam kaydında yaptığı düzeltme: eski ve yeni giriş/çıkış, neden ve düzelten kullanıcı. Satırlar silinmez,
// her düzeltme yeni satırdır. Öğrenci geldiği hâlde okutamadıysa düzeltme yeni bir devam kaydı açar (eski değerler boş).
public class AttendanceCorrection
{
    public int Id { get; set; }

    public int AttendanceId { get; set; }
    public Attendance Attendance { get; set; } = null!;

    public DateTime? OldCheckInAt { get; set; }
    public DateTime? OldCheckOutAt { get; set; }
    public DateTime NewCheckInAt { get; set; }
    public DateTime? NewCheckOutAt { get; set; }

    [MaxLength(500)]
    public string Reason { get; set; } = string.Empty;

    public int CorrectedByUserId { get; set; }
    public User CorrectedByUser { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
