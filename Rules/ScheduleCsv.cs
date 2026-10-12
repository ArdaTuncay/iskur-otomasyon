using System.Globalization;
using System.Text;

namespace IskurOtomasyon.Rules;

// Ders programı CSV dosyasını okur. Her satır bir ders: Gün;Başlangıç;Bitiş;Ders adı
// (örn. "Pazartesi;09:00;11:00;Veri Yapıları"). Excel'in Türkçe CSV kaydı noktalı virgül kullanır; virgül de kabul edilir.
public static class ScheduleCsv
{
    public const int MaxLessons = 40;
    public const long MaxBytes = 100 * 1024;   // 100 KB, bir ders programı için fazlasıyla yeter

    public record Row(DayOfWeek Day, TimeOnly Start, TimeOnly End, string Title);

    private static readonly CultureInfo Turkish = new("tr-TR");
    private static readonly DayOfWeek[] WeekDays =
        { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

    // Dosyayı metne çevirir. Excel CSV'yi bazen UTF-8, bazen Türkçe Windows kodlamasıyla (1254) kaydeder:
    // önce UTF-8 denenir, olmazsa 1254 kullanılır. Böylece "Salı", "Çarşamba" bozulmaz.
    public static string Decode(byte[] bytes)
    {
        try
        {
            return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes).TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);   // .NET'te 1254 kodlamasını açar
            return Encoding.GetEncoding(1254).GetString(bytes);
        }
    }

    // Hata varsa satır numarasıyla mesajını döner. Bir satır bile hatalıysa hiçbir ders kaydedilmez.
    public static string? Parse(string text, List<Row> rows)
    {
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0) continue;

            var separator = line.Contains(';') ? ';' : ',';
            var parts = SplitLine(line, separator);
            if (rows.Count == 0 && Normalize(parts[0]) == "gun") continue;   // başlık satırı: "Gün;Başlangıç;..."

            var lineNo = i + 1;
            if (parts.Count != 4) return $"{lineNo}. satır: 4 alan olmalı (Gün;Başlangıç;Bitiş;Ders).";

            var day = FindDay(parts[0]);
            if (day == null) return $"{lineNo}. satır: gün Pazartesi ile Cuma arasında olmalı (\"{parts[0]}\").";

            string[] formats = { "H:mm", "HH:mm" };
            if (!TimeOnly.TryParseExact(parts[1], formats, out var start) ||
                !TimeOnly.TryParseExact(parts[2], formats, out var end))
            {
                return $"{lineNo}. satır: saatler 09:00 biçiminde olmalı.";
            }
            if (start >= end) return $"{lineNo}. satır: başlangıç saati bitişten önce olmalı.";
            if (parts[3].Length == 0 || parts[3].Length > 100) return $"{lineNo}. satır: ders adı 1–100 karakter olmalı.";

            rows.Add(new Row(day.Value, start, end, parts[3]));
        }

        if (rows.Count == 0) return "Dosyada ders bulunamadı.";
        if (rows.Count > MaxLessons) return $"En fazla {MaxLessons} ders yüklenebilir.";
        return null;
    }

    // Satırı alanlara böler. Tırnak içindeki ayırıcı bölmez: Excel "Fizik; Lab" gibi bir adı tırnakla kaydeder.
    private static List<string> SplitLine(string line, char separator)
    {
        var parts = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        foreach (var c in line)
        {
            if (c == '"') inQuotes = !inQuotes;
            else if (c == separator && !inQuotes)
            {
                parts.Add(current.ToString().Trim());
                current.Clear();
            }
            else current.Append(c);
        }
        parts.Add(current.ToString().Trim());
        return parts;
    }

    // "Salı", "SALI", "Sali" hepsi Salı'dır: Türkçe harfler sadeleştirilip karşılaştırılır
    private static DayOfWeek? FindDay(string text)
    {
        foreach (var day in WeekDays)
        {
            if (Normalize(Turkish.DateTimeFormat.GetDayName(day)) == Normalize(text)) return day;
        }
        return null;
    }

    private static string Normalize(string text)
    {
        return text.Trim().ToLower(Turkish)
            .Replace('ı', 'i').Replace('ş', 's').Replace('ç', 'c')
            .Replace('ğ', 'g').Replace('ü', 'u').Replace('ö', 'o');
    }
}
