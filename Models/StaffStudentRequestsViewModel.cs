using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Models;

// Personelin gördüğü "İzin talepleri" sayfası: öğrencinin izin hakkı özeti ve bütün talepleri. Tablo değildir.
public class StaffStudentRequestsViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public LeaveSummary Leave { get; set; } = new();   // güncel katılım dönemi
    public bool CanOpenAttachment { get; set; }        // belge yalnız Fakülte Yönetimi'ne açılır
    public List<StaffRequestRow> Rows { get; set; } = new();
}

public class StaffRequestRow
{
    public int Id { get; set; }
    public string Type { get; set; } = "";         // "İzin", "Mazeret", "Sağlık raporu"
    public string DateText { get; set; } = "";     // "19 – 23 Ekim 2026"
    public string Duration { get; set; } = "";     // "3 gün"
    public string? DurationNote { get; set; }      // haktan 0 gün düşüyorsa nedeni
    public string Reason { get; set; } = "";
    public string? Description { get; set; }
    public bool HasAttachment { get; set; }
    public string AppliedAt { get; set; } = "";    // başvuru tarihi
    public string StatusLabel { get; set; } = "";
    public string ChipClass { get; set; } = "";
    public string Decision { get; set; } = "—";    // "Karar veren · 21 Eki 2026"
}
