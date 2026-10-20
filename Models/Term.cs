using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// Akademik dönem (örn. 2026–2027 Güz). Dersler ve tatiller bir döneme bağlıdır. Aylık plan döneme bağlı değildir:
// bir ay iki döneme yayılabilir. Vize ve final tarihlerinde öğrenci planı boş bırakabilir (haftalık en az gün aranmaz).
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

    // Sınav dönemleri (Ayarlar > Dönem); tatil tablosunda değil, çünkü sınav günleri seçilebilir, tatiller seçilemez
    public DateOnly? MidtermStart { get; set; }
    public DateOnly? MidtermEnd { get; set; }
    public DateOnly? FinalStart { get; set; }
    public DateOnly? FinalEnd { get; set; }
}
