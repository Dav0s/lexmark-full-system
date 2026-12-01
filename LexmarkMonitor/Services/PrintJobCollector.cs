using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using LexmarkMonitor.Models;

namespace LexmarkMonitor.Services;

/// <summary>
/// Contador de impresiones por usuario: lee el evento 307 del registro
/// "Microsoft-Windows-PrintService/Operational" del servidor de impresion
/// (usuario, documento, impresora, paginas). Hay que habilitar ese registro:
///   wevtutil sl Microsoft-Windows-PrintService/Operational /e:true
/// </summary>
public static class PrintJobCollector
{
    private const string LogName = "Microsoft-Windows-PrintService/Operational";

    public static int Collect(List<PrinterConfig> printers)
    {
        if (!OperatingSystem.IsWindows()) return 0;

        var since = ReadLastTime();
        var xpath = $"*[System[(EventID=307) and TimeCreated[@SystemTime>'{since.ToUniversalTime():yyyy-MM-ddTHH:mm:ss.fffZ}']]]";
        var query = new EventLogQuery(LogName, PathType.LogName, xpath);

        var jobs = new List<PrintJob>();
        var last = since;

        try
        {
            using var reader = new EventLogReader(query);
            for (EventRecord? ev = reader.ReadEvent(); ev != null; ev = reader.ReadEvent())
            {
                using (ev)
                {
                    var time = ev.TimeCreated ?? DateTime.Now;
                    var p = XDocument.Parse(ev.ToXml()).Descendants()
                        .Where(e => e.Name.LocalName.StartsWith("Param")).Select(e => e.Value).ToList();
                    if (p.Count < 8 || !int.TryParse(p[7], out var pages)) continue;

                    var portAndName = p[5] + " " + p[4];
                    var match = printers.FirstOrDefault(c =>
                        portAndName.Contains(c.Ip, StringComparison.OrdinalIgnoreCase) ||
                        p[4].Equals(c.Name, StringComparison.OrdinalIgnoreCase));

                    jobs.Add(new PrintJob
                    {
                        Id = $"{ev.MachineName}:{ev.RecordId}",
                        Time = time,
                        User = p[2],
                        Document = p[1],
                        Printer = match?.Name ?? p[4],
                        Ip = match?.Ip ?? "",
                        Pages = pages,
                        Source = "PrintService"
                    });
                    if (time > last) last = time;
                }
            }
        }
        catch (EventLogNotFoundException) { Console.WriteLine("⚠️ Registro PrintService/Operational no encontrado."); return 0; }
        catch (UnauthorizedAccessException) { Console.WriteLine("⚠️ Sin permisos para leer el registro de impresión (ejecutar como administrador)."); return 0; }
        catch (EventLogException ex) { Console.WriteLine($"⚠️ Registro de impresión: {ex.Message}"); return 0; }

        if (jobs.Count > 0)
        {
            File.AppendAllLines(AppPaths.Jobs, jobs.Select(j => JsonSerializer.Serialize(j)));
            File.WriteAllText(AppPaths.JobsState, last.ToString("O"));
        }
        return jobs.Count;
    }

    private static DateTime ReadLastTime()
    {
        if (File.Exists(AppPaths.JobsState) &&
            DateTime.TryParse(File.ReadAllText(AppPaths.JobsState), null, DateTimeStyles.RoundtripKind, out var t))
            return t;
        return DateTime.Now.AddDays(-30);
    }
}
