using System.Text;

namespace IskurOtomasyon.Rules;

// CSV (Excel açar) yazımı, ek paket yok. Noktalı virgül: Türkçe Excel'in ayırıcısı. BOM: Excel'in dosyayı UTF-8 okuyup
// Türkçe harfleri bozmaması için. Raporlar ve filtreli raporlar aynı kodu kullanır.
public static class CsvText
{
    public static byte[] ToBytes(string[] columns, IEnumerable<string[]> rows)
    {
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(";", columns.Select(Cell)));
        foreach (var row in rows)
        {
            csv.AppendLine(string.Join(";", row.Select(Cell)));
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
    }

    // Bir metin hücresi. =, +, - ya da @ ile başlarsa Excel onu formül sanıp çalıştırabilir:
    // başına tek tırnak konur (formül enjeksiyonu). Ayırıcı ya da tırnak içeren metin tırnak içine alınır.
    public static string Cell(string text)
    {
        if (text.StartsWith('=') || text.StartsWith('+') || text.StartsWith('-') || text.StartsWith('@'))
        {
            text = "'" + text;
        }
        if (text.Contains(';') || text.Contains('"') || text.Contains('\n'))
        {
            text = "\"" + text.Replace("\"", "\"\"") + "\"";
        }
        return text;
    }
}
