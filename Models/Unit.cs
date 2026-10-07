using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// Öğrencilerin çalıştığı birim (Bilgi İşlem, Dekanlık gibi) ve o birimin günlük kontenjanı.
public class Unit
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    // Birimler ekranındaki artır/azalt sınırı: 1–30
    [Range(1, 30)]
    public int DailyQuota { get; set; }
}
