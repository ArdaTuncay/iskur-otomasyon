using System.Text;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Türkçe ekler ve Türkçe sıralama (TurkishText), e-posta temizleme (EmailRules) ve ders programı CSV okuma (ScheduleCsv).
public class TextAndCsvTests
{
    [Theory]
    [InlineData(6, 8, "6'dan 8'e")]
    [InlineData(5, 10, "5'ten 10'a")]
    [InlineData(3, 2, "3'ten 2'ye")]
    [InlineData(20, 30, "20'den 30'a")]
    public void FromTo_uses_correct_suffixes(int from, int to, string expected)
    {
        Assert.Equal(expected, TurkishText.FromTo(from, to));
    }

    [Theory]
    [InlineData("Elif Kaya", "Elif Kaya'nın")]
    [InlineData("Mert Yıldız", "Mert Yıldız'ın")]
    [InlineData("Burak Çelik", "Burak Çelik'in")]
    [InlineData("Can Öztürk", "Can Öztürk'ün")]
    [InlineData("Ali Koç", "Ali Koç'un")]
    public void Genitive_follows_vowel_harmony(string name, string expected)
    {
        Assert.Equal(expected, TurkishText.Genitive(name));
    }

    [Fact]
    public void Parse_reads_header_quotes_and_turkish_day_names()
    {
        var text = "Gün;Başlangıç;Bitiş;Ders\r\nPazartesi;09:00;11:00;Veri Yapıları\r\nSali;8:30;10:00;\"Fizik; Lab\"\r\n";
        var rows = new List<ScheduleCsv.Row>();

        Assert.Null(ScheduleCsv.Parse(text, rows));
        Assert.Equal(2, rows.Count);
        Assert.Equal(DayOfWeek.Tuesday, rows[1].Day);
        Assert.Equal(new TimeOnly(8, 30), rows[1].Start);
        Assert.Equal("Fizik; Lab", rows[1].Title);
    }

    [Theory]
    [InlineData("Cumartesi;09:00;11:00;Kurs", "1. satır: gün Pazartesi ile Cuma arasında olmalı (\"Cumartesi\").")]
    [InlineData("Pazartesi;11:00;09:00;Matematik", "1. satır: başlangıç saati bitişten önce olmalı.")]
    [InlineData("Pazartesi;9;11;Matematik", "1. satır: saatler 09:00 biçiminde olmalı.")]
    [InlineData("Pazartesi;09:00;11:00", "1. satır: 4 alan olmalı (Gün;Başlangıç;Bitiş;Ders).")]
    [InlineData("Gün;Başlangıç;Bitiş;Ders", "Dosyada ders bulunamadı.")]
    public void Parse_returns_line_numbered_errors(string text, string expected)
    {
        Assert.Equal(expected, ScheduleCsv.Parse(text, new List<ScheduleCsv.Row>()));
    }

    [Fact]
    public void Decode_reads_both_utf8_and_turkish_windows_encoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var windows1254 = Encoding.GetEncoding(1254).GetBytes("Çarşamba");
        var utf8WithBom = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("Çarşamba")).ToArray();

        Assert.Equal("Çarşamba", ScheduleCsv.Decode(windows1254));
        Assert.Equal("Çarşamba", ScheduleCsv.Decode(utf8WithBom));
    }

    [Fact]
    public void Turkish_comparer_puts_turkish_letters_in_alphabet_order()
    {
        var names = new[] { "Öğrenci İşleri", "Dekanlık", "Çevre", "Cami", "İLTEK", "Işık", "Ofis" };
        var sorted = names.OrderBy(n => n, TurkishText.Comparer).ToArray();
        Assert.Equal(new[] { "Cami", "Çevre", "Dekanlık", "Işık", "İLTEK", "Ofis", "Öğrenci İşleri" }, sorted);
    }

    [Fact]
    public void Email_clean_trims_and_turns_blank_into_null()
    {
        Assert.Equal("elif@example.com", EmailRules.Clean("  elif@example.com "));
        Assert.Null(EmailRules.Clean("   "));
        Assert.Null(EmailRules.Clean(null));
    }
}
