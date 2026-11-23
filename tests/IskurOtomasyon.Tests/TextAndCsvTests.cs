using System.IO.Compression;
using System.Text;
using IskurOtomasyon.Rules;

namespace IskurOtomasyon.Tests;

// Türkçe ekler ve Türkçe sıralama (TurkishText), e-posta temizleme (EmailRules), ders programı CSV okuma (ScheduleCsv)
// ve Excel dosyası yazımı (XlsxFile).
public class TextAndCsvTests
{
    [Theory]
    [InlineData(6, 8, "6'dan 8'e")]
    [InlineData(5, 10, "5'ten 10'a")]
    [InlineData(3, 2, "3'ten 2'ye")]
    [InlineData(20, 30, "20'den 30'a")]
    [InlineData(40, 50, "40'tan 50'ye")]   // izin hakkı ve devamsızlık sınırı 60'a kadar girilebilir
    [InlineData(60, 70, "60'tan 70'e")]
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

    // Excel dosyası bir zip: sayfada sütun genişliği en uzun yazıya göre, sayı sayı olarak, metin XML kaçışıyla, boş hücre yazılmaz
    [Fact]
    public void Xlsx_has_column_widths_numbers_and_escaped_text()
    {
        var rows = new List<string[]> { new[] { "104", "Ali Yılmaz & Ortak", "6,5", "" } };
        var bytes = XlsxFile.ToBytes("Aylık planlar", new[] { "No", "Ad soyad", "Gün", "3 Kas Sal" }, rows);

        using var zip = new ZipArchive(new MemoryStream(bytes));
        using var reader = new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        var sheet = reader.ReadToEnd();
        Assert.NotNull(zip.GetEntry("[Content_Types].xml"));
        Assert.Contains("<col min=\"2\" max=\"2\" width=\"20\" customWidth=\"1\"/>", sheet);
        Assert.Contains("<c r=\"A2\"><v>104</v></c>", sheet);
        Assert.Contains("<c r=\"C2\"><v>6.5</v></c>", sheet);
        Assert.Contains("Ali Yılmaz &amp; Ortak", sheet);
        Assert.DoesNotContain("r=\"D2\"", sheet);
    }

    // T.C. (11 hane), telefon (0 ile başlar) ve tutar ("1.375,00") metin kalır; 31 karakterden uzun sayfa adı kısaltılır
    [Fact]
    public void Xlsx_keeps_id_phone_and_amount_as_text_and_shortens_sheet_name()
    {
        var rows = new List<string[]> { new[] { "12345678901", "05550000104", "1.375,00" } };
        var bytes = XlsxFile.ToBytes("İlişik kesme değerlendirmesi gerekenler", new[] { "T.C.", "Telefon", "Tutar" }, rows);

        using var zip = new ZipArchive(new MemoryStream(bytes));
        using var sheetReader = new StreamReader(zip.GetEntry("xl/worksheets/sheet1.xml")!.Open());
        using var bookReader = new StreamReader(zip.GetEntry("xl/workbook.xml")!.Open());
        var sheet = sheetReader.ReadToEnd();
        Assert.Contains("<c r=\"A2\" t=\"inlineStr\"><is><t>12345678901</t></is></c>", sheet);
        Assert.Contains("<c r=\"B2\" t=\"inlineStr\"><is><t>05550000104</t></is></c>", sheet);
        Assert.Contains("<c r=\"C2\" t=\"inlineStr\"><is><t>1.375,00</t></is></c>", sheet);
        Assert.Contains("name=\"İlişik kesme değerlendirmesi ge\"", bookReader.ReadToEnd());
    }
}
