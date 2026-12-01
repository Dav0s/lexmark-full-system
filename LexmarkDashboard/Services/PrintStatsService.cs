using System.Globalization;
using System.Text;
using System.Text.Json;
using LexmarkDashboard.Models;

namespace LexmarkDashboard.Services;

public class PrintStatsService
{
    private static readonly JsonSerializerOptions Opt = new() { PropertyNameCaseInsensitive = true };

    public static List<PrintJob> LoadJobs()
    {
        var list = new List<PrintJob>();
        if (!File.Exists(AppPaths.Jobs)) return list;
        // FileShare.ReadWrite: el monitor puede estar escribiendo
        using var fs = new FileStream(AppPaths.Jobs, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var sr = new StreamReader(fs);
        string? line;
        while ((line = sr.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            try { var j = JsonSerializer.Deserialize<PrintJob>(line, Opt); if (j != null) list.Add(j); } catch { }
        }
        return list;
    }

    private record CounterRow(DateTime Time, string Printer, long Total);

    private static List<CounterRow> LoadCounters()
    {
        var list = new List<CounterRow>();
        if (!File.Exists(AppPaths.Counters)) return list;
        using var fs = new FileStream(AppPaths.Counters, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var sr = new StreamReader(fs);
        string? line;
        while ((line = sr.ReadLine()) != null)
        {
            try
            {
                using var d = JsonDocument.Parse(line);
                var r = d.RootElement;
                list.Add(new CounterRow(r.GetProperty("Time").GetDateTime(), r.GetProperty("Printer").GetString() ?? "", r.GetProperty("Total").GetInt64()));
            }
            catch { }
        }
        return list;
    }

    public static IEnumerable<PrintJob> Filter(DateTime from, DateTime to, string? user, string? printer)
    {
        var end = to.Date.AddDays(1);
        return LoadJobs().Where(j => j.Time >= from.Date && j.Time < end
            && (string.IsNullOrWhiteSpace(user) || j.User.Contains(user, StringComparison.OrdinalIgnoreCase))
            && (string.IsNullOrWhiteSpace(printer) || j.Printer.Equals(printer, StringComparison.OrdinalIgnoreCase)));
    }

    public PrintStatsViewModel Build(DateTime from, DateTime to, string? user, string? printer)
    {
        var all = LoadJobs();
        var jobs = Filter(from, to, user, printer).ToList();
        var vm = new PrintStatsViewModel
        {
            From = from, To = to, User = user, Printer = printer,
            AllPrinters = all.Select(j => j.Printer).Distinct().OrderBy(x => x).ToList(),
            TotalPages = jobs.Sum(j => j.Pages),
            TotalJobs = jobs.Count,
            ByUser = jobs.GroupBy(j => j.User).Select(g => (g.Key, g.Sum(x => x.Pages), g.Count())).OrderByDescending(x => x.Item2).ToList(),
            ByPrinter = jobs.GroupBy(j => j.Printer).Select(g => (g.Key, g.Sum(x => x.Pages), g.Count())).OrderByDescending(x => x.Item2).ToList(),
            ByDay = jobs.GroupBy(j => j.Time.Date).OrderBy(g => g.Key).Select(g => (g.Key, g.Sum(x => x.Pages))).ToList(),
            Recent = jobs.OrderByDescending(j => j.Time).Take(50).ToList(),
        };

        // Paginas segun el contador del propio equipo (primer y ultimo registro del rango)
        var end = to.Date.AddDays(1);
        vm.DeviceCounters = LoadCounters().Where(c => c.Time >= from.Date && c.Time < end)
            .GroupBy(c => c.Printer)
            .Select(g => { var o = g.OrderBy(x => x.Time).ToList(); return (g.Key, o.First().Total, o.Last().Total, o.Last().Total - o.First().Total); })
            .OrderBy(x => x.Key).ToList();
        return vm;
    }

    public static string ToCsv(IEnumerable<PrintJob> jobs)
    {
        var sb = new StringBuilder("Fecha;Usuario;Impresora;Documento;Paginas;Origen\n");
        foreach (var j in jobs.OrderBy(x => x.Time))
            sb.AppendLine($"{j.Time:yyyy-MM-dd HH:mm:ss};\"{j.User}\";\"{j.Printer}\";\"{j.Document.Replace('"', ' ')}\";{j.Pages};{j.Source}");
        return sb.ToString();
    }

    /// <summary>Importa un CSV de contabilidad de trabajos (p. ej. exportado del EWS Lexmark). Detecta columnas por nombre.</summary>
    public static (int added, int skipped) ImportCsv(Stream csv, string printerFallback)
    {
        using var sr = new StreamReader(csv, Encoding.UTF8, true);
        var header = sr.ReadLine();
        if (header == null) return (0, 0);
        var sep = header.Count(c => c == ';') >= header.Count(c => c == ',') ? ';' : ',';
        var cols = header.Split(sep).Select(c => c.Trim().Trim('"').ToLowerInvariant()).ToList();

        int Find(params string[] names) => cols.FindIndex(c => names.Any(n => c.Contains(n)));
        int iUser = Find("usuario", "user", "owner"), iPages = Find("páginas", "paginas", "pages", "impresiones"),
            iDate = Find("fecha", "date", "time", "hora"), iPrinter = Find("impresora", "printer", "device", "equipo"),
            iDoc = Find("documento", "document", "job", "trabajo", "name", "nombre");
        if (iUser < 0 || iPages < 0) throw new InvalidDataException("El CSV debe tener columnas de usuario y páginas.");

        var existing = LoadJobs().Select(j => j.Id).ToHashSet();
        var toAdd = new List<string>();
        int skipped = 0;
        string? line;
        while ((line = sr.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var f = line.Split(sep).Select(x => x.Trim().Trim('"')).ToArray();
            string Get(int i) => i >= 0 && i < f.Length ? f[i] : "";
            if (!int.TryParse(Get(iPages), out var pages) || string.IsNullOrWhiteSpace(Get(iUser))) { skipped++; continue; }
            DateTime.TryParse(Get(iDate), new CultureInfo("es-ES"), DateTimeStyles.None, out var time);
            if (time == default) time = DateTime.Now;

            var job = new PrintJob
            {
                Time = time, User = Get(iUser), Pages = pages, Document = Get(iDoc),
                Printer = string.IsNullOrWhiteSpace(Get(iPrinter)) ? printerFallback : Get(iPrinter), Source = "CSV"
            };
            job.Id = $"csv:{job.Time:yyyyMMddHHmmss}:{job.User}:{job.Printer}:{job.Pages}:{job.Document}";
            if (!existing.Add(job.Id)) { skipped++; continue; }
            toAdd.Add(JsonSerializer.Serialize(job));
        }
        if (toAdd.Count > 0)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AppPaths.Jobs)!);
            File.AppendAllLines(AppPaths.Jobs, toAdd);
        }
        return (toAdd.Count, skipped);
    }
}
