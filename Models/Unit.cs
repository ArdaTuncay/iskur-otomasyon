using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// Öğrencilerin çalıştığı birim (Bilgi İşlem, Dekanlık gibi) ve o birimin günlük kontenjanı.
// Aynı adla iki birim olamaz (Birimler sayfası da kontrol eder, veritabanı ayrıca engeller).
[Index(nameof(Name), IsUnique = true)]
public class Unit
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    // Birimler ekranındaki artır/azalt sınırı: 1–30
    [Range(1, 30)]
    public int DailyQuota { get; set; }
}
