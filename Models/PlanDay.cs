using Microsoft.EntityFrameworkCore;

namespace IskurOtomasyon.Models;

// Aylık plandaki bir çalışma günü: gerçek tarih, vardiya (tam gün / öğleden önce / öğleden sonra) ve plan anındaki birim.
// Birim burada saklanır: kontenjan sayımı ve QR'daki birim kontrolü buna bakar, öğrencinin birimi sonradan değişse de
// geçmiş bozulmaz. Devam kaydı (Attendance) plan gününe bağlıdır; devamı olan gün plandan çıkarılamaz.
[Index(nameof(MonthlyPlanId), nameof(WorkDate), IsUnique = true)]
[Index(nameof(UnitId), nameof(WorkDate))]   // kontenjan sayımı için
public class PlanDay
{
    public int Id { get; set; }

    public int MonthlyPlanId { get; set; }
    public MonthlyPlan MonthlyPlan { get; set; } = null!;

    public DateOnly WorkDate { get; set; }
    public WorkShift Shift { get; set; }

    public int UnitId { get; set; }
    public Unit Unit { get; set; } = null!;

    // Plan anında seçilen vardiya bir dersle çakışıyor muydu (takvimde sarı gün; öğrenci açıklama yazar)
    public bool HasLessonConflict { get; set; }

    public Attendance? Attendance { get; set; }
}
