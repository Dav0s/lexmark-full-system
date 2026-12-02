using System.Text.RegularExpressions;

namespace LexmarkMonitor.Services;

/// <summary>Lee el contador total de paginas del equipo (best effort, depende del firmware).</summary>
public static class PageCounterReader
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(8) };

    private static readonly string[] Paths =
    {
        "/cgi-bin/dynamic/printer/config/reports/menusettings.html",
        "/cgi-bin/dynamic/printer/PrinterStatus.html",
        "/webglue/content?c=Status",
        "/cgi-bin/dynamic/printer/config/reports/deviceinfo.html",
    };

    private static readonly Regex Pattern = new(
        @"(?:Total\s+de\s+p[aá]ginas|Total\s+pages|P[aá]ginas\s+impresas|Pages\s+printed|Contador\s+de\s+p[aá]ginas)[^0-9]{0,200}?(\d[\d\.,]*)",
        RegexOptions.IgnoreCase | RegexOptions.Singleline);

    public static async Task<long?> ReadAsync(string ip)
    {
        foreach (var path in Paths)
        {
            try
            {
                var html = await Http.GetStringAsync($"http://{ip}{path}");
                html = Regex.Replace(html, "<[^>]+>", " ");
                var m = Pattern.Match(html);
                if (m.Success && long.TryParse(m.Groups[1].Value.Replace(".", "").Replace(",", ""), out var n))
                    return n;
            }
            catch { /* siguiente ruta */ }
        }
        return null;
    }
}
