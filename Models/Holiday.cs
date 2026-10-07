using System.ComponentModel.DataAnnotations;

namespace IskurOtomasyon.Models;

// Bu günlerde seçim yapılamaz ve devamsızlık yazılmaz
public class Holiday
{
    public int Id { get; set; }

    public int TermId { get; set; }
    public Term Term { get; set; } = null!;

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }

    public HolidayKind Kind { get; set; }
}
