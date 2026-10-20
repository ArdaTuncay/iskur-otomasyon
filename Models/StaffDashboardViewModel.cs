namespace IskurOtomasyon.Models;

// Personel Genel Bakış sayfasının göstereceği veriler: DashboardLoader doldurur, view sadece gösterir. Tablo değildir.
public class StaffDashboardViewModel
{
    public DateOnly Today { get; set; }

    // Dört sayı kutusu
    public int ExpectedCount { get; set; }     // bugün çalışacak (onaylı seçim)
    public int TotalQuota { get; set; }        // tüm birimlerin günlük kontenjan toplamı
    public int WorkingCount { get; set; }      // girişi var, çıkışı yok
    public int NotArrivedCount { get; set; }   // onaylı ama girişi yok
    public int ExcuseCount { get; set; }       // bugün çalışacak öğrencilerin bugüne denk gelen (bekleyen/onaylı) mazeretleri

    // Bekleyen onaylar (Onaylar sayfasındaki bekleyen satırlar)
    public int PendingPlanCount { get; set; }   // bekleyen aylık plan
    public int PendingLeaveCount { get; set; }
    public int PendingExcuseCount { get; set; }
    public int PendingHealthCount { get; set; }
    public int PendingRequestCount => PendingLeaveCount + PendingExcuseCount + PendingHealthCount;
    public int PendingTotal => PendingPlanCount + PendingRequestCount;

    // Bugünün çalışma listesi (en fazla 20 satır gösterilir)
    public List<DashboardRow> Rows { get; set; } = new();
    public int TotalRowCount { get; set; }

    // Uyarılar kartı: devamsızlık sınırına ya da izin hakkına yaklaşan/aşan öğrenciler
    public List<DashboardWarning> Warnings { get; set; } = new();
}

public class DashboardWarning
{
    public int StudentId { get; set; }
    public string StudentName { get; set; } = "";
    public string Text { get; set; } = "";       // "Devamsızlık sınırı aşıldı"
    public string Detail { get; set; } = "";     // "Devamsızlık 6 / 5 · izin kalan 8 gün"
    public string ChipClass { get; set; } = "";
    public bool IsSevere { get; set; }
}

public class DashboardRow
{
    public string StudentName { get; set; } = "";
    public string Department { get; set; } = "";
    public string Unit { get; set; } = "";
    public string CheckInText { get; set; } = "—";
    public string Status { get; set; } = "";
    public string ChipClass { get; set; } = "";
    public int SortOrder { get; set; }          // 0 gelmedi, 1 çalışıyor, 2 tamamladı
}
