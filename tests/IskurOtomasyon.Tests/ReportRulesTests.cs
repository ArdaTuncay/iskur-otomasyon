using System.Text;
using IskurOtomasyon.Models;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Filtreli raporlar: rapor listesi ve yetki (ReportCatalog), tarih aralığı (ReportFilter), CSV yazımı (CsvText).
public class ReportRulesTests
{
    [Fact]
    public void Personal_data_reports_are_only_for_staff()
    {
        Assert.Contains(ReportCatalog.For(isStaff: true), r => r.Key == ReportCatalog.MonthEnd);
        Assert.Contains(ReportCatalog.For(isStaff: true), r => r.Key == ReportCatalog.Payment);
        Assert.DoesNotContain(ReportCatalog.For(isStaff: false), r => ReportCatalog.HasPersonalData(r.Key));
        Assert.Equal("student-monthly", ReportCatalog.Find(ReportCatalog.MonthEnd, isStaff: false).Key);   // yetkisiz → ilk rapor
        Assert.Equal("student-monthly", ReportCatalog.Find(ReportCatalog.Payment, isStaff: false).Key);
        Assert.Equal("student-monthly", ReportCatalog.Find("olmayan", isStaff: true).Key);
    }

    [Fact]
    public void Filter_range_is_the_month_or_the_whole_year()
    {
        var month = new ReportFilter { Year = 2026, Month = 2 };
        Assert.Equal((new DateOnly(2026, 2, 1), new DateOnly(2026, 2, 28)), (month.From(), month.To()));
        var year = new ReportFilter { Year = 2026 };
        Assert.Equal((new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)), (year.From(), year.To()));
    }

    [Fact]
    public void Csv_escapes_formulas_and_separators()
    {
        Assert.Equal("'=1+1", CsvText.Cell("=1+1"));
        Assert.Equal("\"a;b\"", CsvText.Cell("a;b"));
        var text = Encoding.UTF8.GetString(CsvText.ToBytes(new[] { "Ad", "Saat" }, new[] { new[] { "Elif", "7" } }));
        Assert.StartsWith("﻿Ad;Saat", text);   // BOM: Excel Türkçe harfleri doğru okur
        Assert.Contains("Elif;7", text);
    }
}
