using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Models;

// Öğrencinin İzinler sayfası (/Student/Leaves): izin hakkı özeti ve bütün izinler (geçmiş yıllar dahil). Tablo değildir.
public class StudentLeavesViewModel
{
    public LeaveSummary Leave { get; set; } = new();   // güncel katılım dönemi
    public List<LeaveRow> Rows { get; set; } = new();
}

// Personelin öğrenci İzinler sayfası (/Staff/Students/{id}/Leaves), salt okunur
public class StaffStudentLeavesViewModel
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public LeaveSummary Leave { get; set; } = new();
    public List<LeaveRow> Rows { get; set; } = new();
}

// Çalışma Planı'nda dokunulan onaylı günün kartı: "İzin al" ya da "İzni geri al"
public class LeaveDayCard
{
    public DateOnly Date { get; set; }
    public string Title { get; set; } = "";        // "25 Kasım Çarşamba"
    public string ShiftText { get; set; } = "";    // "Tam gün · 09:00–16:00"
    public decimal Days { get; set; }              // haktan düşecek gün: 1 ya da 0,5
    public bool IsLeave { get; set; }              // izinli gün: düğme "İzni geri al"
    public string? Blocked { get; set; }           // düğme neden pasif (yoksa boş)
    public LeaveSummary Leave { get; set; } = new();
}

// İzin listelerinde bir satır (öğrenci ve personel aynı satırı kullanır)
public class LeaveRow
{
    public string DateText { get; set; } = "";     // "25 Kasım 2026 Çarşamba"
    public string Days { get; set; } = "";         // "1 gün" ya da "0,5 gün"
    public string TakenText { get; set; } = "";    // "Alındı 20 Kas 2026" (geri alındıysa tarihi de)
    public string StatusLabel { get; set; } = "";  // "İzinli" ya da "Geri alındı"
    public string ChipClass { get; set; } = "";
}
