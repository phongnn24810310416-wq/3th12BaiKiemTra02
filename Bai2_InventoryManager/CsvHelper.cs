using System.Globalization;
using System.Text;

namespace Bai2_InventoryManager;

/// <summary>Đọc/ghi CSV chuẩn (có xử lý dấu ngoặc kép, dấu phẩy trong giá trị).</summary>
public static class CsvHelper
{
    public const string Header = "Id,Name,Category,Price,Quantity,ImagePath";

    public static void Export(string path, IEnumerable<Product> products)
    {
        var sb = new StringBuilder();
        sb.AppendLine(Header);
        foreach (var p in products)
        {
            sb.AppendLine(string.Join(",",
                Escape(p.Id), Escape(p.Name), Escape(p.Category),
                p.Price.ToString(CultureInfo.InvariantCulture),
                p.Quantity.ToString(CultureInfo.InvariantCulture),
                Escape(p.ImagePath)));
        }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true)); // BOM để Excel đọc đúng tiếng Việt
    }

    public static List<Product> Import(string path, out int errorCount)
    {
        errorCount = 0;
        var result = new List<Product>();
        var lines = File.ReadAllLines(path, Encoding.UTF8).Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
        if (lines.Count == 0) return result;

        // Tự nhận dạng dấu phân cách: phẩy hoặc chấm phẩy
        char sep = lines[0].Contains(',') ? ',' : ';';
        int start = ParseLine(lines[0], sep)[0].Trim().Equals("Id", StringComparison.OrdinalIgnoreCase) ? 1 : 0;

        for (int i = start; i < lines.Count; i++)
        {
            var f = ParseLine(lines[i], sep);
            if (f.Count < 5 || !TryDecimal(f[3], out var price) || !int.TryParse(f[4].Trim(), out var qty)
                || string.IsNullOrWhiteSpace(f[1]))
            {
                errorCount++;
                continue;
            }
            result.Add(new Product
            {
                Id = f[0].Trim(),
                Name = f[1].Trim(),
                Category = f[2].Trim(),
                Price = price,
                Quantity = qty,
                ImagePath = f.Count > 5 ? f[5].Trim() : ""
            });
        }
        return result;
    }

    private static bool TryDecimal(string s, out decimal v) =>
        decimal.TryParse(s.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out v) ||
        decimal.TryParse(s.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out v);

    private static string Escape(string s)
    {
        s ??= "";
        return s.IndexOfAny(new[] { ',', ';', '"', '\n', '\r' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    }

    public static List<string> ParseLine(string line, char sep)
    {
        var res = new List<string>();
        var sb = new StringBuilder();
        bool inQuotes = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = false;
                }
                else sb.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == sep) { res.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        res.Add(sb.ToString());
        return res;
    }
}
