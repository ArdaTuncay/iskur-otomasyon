using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

public class Term
{
    public int Id { get; set; }

    // Örn. "2026–2027 Güz"
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    // Aynı anda tek aktif dönem olmalı; bu kural DbContext'te filtreli unique index ile verilecek
    public bool IsActive { get; set; }
}
