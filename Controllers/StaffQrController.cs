using IskurOtomasyon.Data;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace IskurOtomasyon.Controllers;

// Personelin birimde gösterdiği QR Ekranı (/Staff/Qr). Birim seçilir, o birim için imzalı ve süreli bir kod üretilir
// ve QR olarak çizilir. Sayfa kodu süre dolmadan JavaScript ile yeniler (wwwroot/js/qr.js).
[Authorize(Roles = "Staff")]
[Route("Staff/Qr")]
public class StaffQrController : Controller
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;

    public StaffQrController(AppDbContext db, IConfiguration config, IWebHostEnvironment env)
    {
        _db = db;
        _config = config;
        _env = env;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(int? unitId)
    {
        var rules = new WorkDayRules(await _db.Settings.ToListAsync());
        var signingKey = _config["QrSigningKey"] ?? throw new InvalidOperationException("QrSigningKey ayarı bulunamadı.");
        var qr = new QrToken(signingKey, rules.QrRefreshSeconds);

        var units = await _db.Units.OrderBy(u => u.Id).ToListAsync();
        var unit = units.FirstOrDefault(u => u.Id == unitId) ?? units[0];

        // QR'ın içeriği öğrenci sayfasının adresidir: https://sunucu/Student/Qr?t=imzalı-kod
        var now = DateTime.UtcNow;
        var link = Url.Action("Index", "StudentQr", new { t = qr.Create(unit.Id, now) }, Request.Scheme)!;

        var model = new StaffQrViewModel
        {
            Units = units,
            SelectedUnitId = unit.Id,
            QrSvg = DrawQr(link),
            SecondsLeft = qr.SecondsLeft(now),
            WindowSeconds = rules.QrRefreshSeconds,
            ScanLink = _env.IsDevelopment() ? link : null,   // canlıda gösterilmez
            RecentScans = await GetRecentScansAsync(rules, unit.Id)
        };
        return View(model);
    }

    // Bugün bu birimde yapılan son 5 okutma. Her kayıt en fazla iki okutma üretir (giriş ve çıkış).
    private async Task<List<QrScanItem>> GetRecentScansAsync(WorkDayRules rules, int unitId)
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        var records = await _db.Attendances
            .Include(a => a.PlanDay.MonthlyPlan.Student.User)
            .Where(a => a.PlanDay.UnitId == unitId && a.PlanDay.WorkDate == today)
            .ToListAsync();

        var scans = new List<(DateTime Time, QrScanItem Item)>();
        foreach (var record in records)
        {
            var checkInTime = record.CheckInAt.ToLocalTime();
            var checkIn = new QrScanItem { StudentName = record.PlanDay.MonthlyPlan.Student.User.FullName, Label = "Giriş", ChipClass = "chip--success" };
            if (record.IsLate)
            {
                checkIn.Label = "Geç giriş";
                checkIn.ChipClass = "chip--warning";
            }
            checkIn.TimeText = checkInTime.ToString("HH:mm");
            scans.Add((checkInTime, checkIn));

            if (record.CheckOutAt != null)
            {
                var checkOutTime = record.CheckOutAt.Value.ToLocalTime();
                var checkOut = new QrScanItem { StudentName = record.PlanDay.MonthlyPlan.Student.User.FullName, Label = "Çıkış", ChipClass = "" };
                checkOut.TimeText = checkOutTime.ToString("HH:mm");
                scans.Add((checkOutTime, checkOut));
            }
        }
        return scans.OrderByDescending(s => s.Time).Take(5).Select(s => s.Item).ToList();
    }

    // Metni QR görseline (SVG) çevirir. SVG, ekranda kalite kaybı olmadan her boyuta uyar.
    private static string DrawQr(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        var svg = new SvgQRCode(data);
        return svg.GetGraphic(10, "#15212B", "#FFFFFF", true, SvgQRCode.SizingMode.ViewBoxAttribute);
    }
}
