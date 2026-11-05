using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;

namespace IskurOtomasyon.Rules;

// Excel dosyası (.xlsx) yazımı, ek paket yok (5 Kasım, kullanıcı isteği: her CSV indirmenin yanında "Excel indir"). .xlsx aslında birkaç
// XML dosyasından oluşan bir zip'tir; .NET'in kendi ZipArchive sınıfıyla yazılır. CSV'den farkı: sütun genişliği dosyada durur
// (en uzun yazıya göre), sayılar sayı olarak yazılır. Metin hücresi formül olarak çalışmaz, CSV'deki tırnak kaçışı gerekmez.
public static class XlsxFile
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Rels = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const string DocRels = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string ContentTypes =
        "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
        "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
        "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
        "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
        "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
        "</Types>";

    // Tek sayfalık çalışma kitabı: ilk satır başlıklar, sonra satırlar (CsvText.ToBytes ile aynı girdi).
    // Excel sayfa adı en fazla 31 karakter olabilir, uzun rapor adı kısaltılır.
    public static byte[] ToBytes(string sheetName, string[] columns, IEnumerable<string[]> rows)
    {
        var list = rows.ToList();
        if (sheetName.Length > 31) sheetName = sheetName[..31];
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(zip, "[Content_Types].xml", ContentTypes);
            Add(zip, "_rels/.rels", $"<Relationships xmlns=\"{Rels}\"><Relationship Id=\"rId1\" Type=\"{DocRels}/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
            Add(zip, "xl/workbook.xml", $"<workbook xmlns=\"{Main}\" xmlns:r=\"{DocRels}\"><sheets><sheet name=\"{SecurityElement.Escape(sheetName)}\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            Add(zip, "xl/_rels/workbook.xml.rels", $"<Relationships xmlns=\"{Rels}\"><Relationship Id=\"rId1\" Type=\"{DocRels}/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            Add(zip, "xl/worksheets/sheet1.xml", Sheet(columns, list));
        }
        return stream.ToArray();
    }

    // Sayfa: önce sütun genişlikleri (en uzun yazı + 2 karakter, en fazla 50), sonra satırlar
    private static string Sheet(string[] columns, List<string[]> rows)
    {
        var xml = new StringBuilder($"<worksheet xmlns=\"{Main}\"><cols>");
        for (var i = 0; i < columns.Length; i++)
        {
            var longest = columns[i].Length;
            foreach (var row in rows)
            {
                longest = Math.Max(longest, row[i].Length);
            }
            var width = Math.Min(longest + 2, 50);
            xml.Append($"<col min=\"{i + 1}\" max=\"{i + 1}\" width=\"{width}\" customWidth=\"1\"/>");
        }
        xml.Append("</cols><sheetData>");
        AppendRow(xml, 1, columns);
        for (var r = 0; r < rows.Count; r++)
        {
            AppendRow(xml, r + 2, rows[r]);
        }
        // Metin olarak kalan sayı benzeri hücrelerde (T.C., telefon, tutar) Excel'in yeşil uyarı üçgeni gösterilmez
        xml.Append($"</sheetData><ignoredErrors><ignoredError sqref=\"A1:{ColumnName(columns.Length - 1)}{rows.Count + 1}\" numberStoredAsText=\"1\"/></ignoredErrors></worksheet>");
        return xml.ToString();
    }

    // Bir satır; boş hücre yazılmaz. Hücre adresi "A1", "B1" … biçiminde.
    private static void AppendRow(StringBuilder xml, int rowNumber, string[] cells)
    {
        xml.Append($"<row r=\"{rowNumber}\">");
        for (var i = 0; i < cells.Length; i++)
        {
            var reference = ColumnName(i) + rowNumber;
            if (IsNumber(cells[i], out var number))
            {
                xml.Append($"<c r=\"{reference}\"><v>{number.ToString(CultureInfo.InvariantCulture)}</v></c>");
            }
            else if (cells[i] != "")
            {
                xml.Append($"<c r=\"{reference}\" t=\"inlineStr\"><is><t>{SecurityElement.Escape(cells[i])}</t></is></c>");
            }
        }
        xml.Append("</row>");
    }

    // "104", "8", "6,5" sayı olarak yazılır, Excel'de toplanabilir. Metin kalır: 0 ile başlayan (telefon), 10 karakterden
    // uzun (11 haneli T.C. bilimsel gösterime dönmesin) ve binlik ayırıcılı ("1.375,00", ekrandaki gibi görünsün) değerler.
    private static bool IsNumber(string text, out decimal number)
    {
        number = 0;
        if (text.Length > 10) return false;
        if (text.Length > 1 && text[0] == '0' && char.IsDigit(text[1])) return false;
        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, new CultureInfo("tr-TR"), out number);
    }

    // Sütun harfi: 0 → A, 25 → Z, 26 → AA
    private static string ColumnName(int index)
    {
        var name = "";
        var number = index + 1;
        while (number > 0)
        {
            var remainder = (number - 1) % 26;
            name = (char)('A' + remainder) + name;
            number = (number - 1) / 26;
        }
        return name;
    }

    private static void Add(ZipArchive zip, string path, string xml)
    {
        using var writer = new StreamWriter(zip.CreateEntry(path).Open(), new UTF8Encoding(false));
        writer.Write("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" + xml);
    }
}
