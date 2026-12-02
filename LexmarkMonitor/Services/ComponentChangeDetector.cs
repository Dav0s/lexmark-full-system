using System.Text.Json;
using LexmarkMonitor.Models;

namespace LexmarkMonitor.Services;

/// <summary>
/// Detecta reemplazos comparando cada nivel con el último valor válido: si sube
/// MinimumIncrease puntos o más, anota un cambio para confirmar en el Dashboard.
/// </summary>
public static class ComponentChangeDetector
{
    private const int MinimumIncrease = 20;

    public static int Detect(List<PrinterConfig> printers, List<PrinterStatus> results)
    {
        var levels = File.Exists(AppPaths.Levels)
            ? JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(AppPaths.Levels)) ?? new()
            : new Dictionary<string, int>();
        var detections = new List<string>();

        foreach (var status in results)
        {
            var model = printers.FirstOrDefault(p => p.Ip == status.Ip)?.Model ?? "";
            var readings = new (string Component, int? Level)[]
            {
                ("Black", status.Black), ("Cyan", status.Cyan), ("Magenta", status.Magenta),
                ("Yellow", status.Yellow), ("Fuser", status.Fuser), ("BlackImageUnit", status.BlackImageUnit),
                ("ColorImageKit", status.ColorImageKit), ("TransferModule", status.TransferModule)
            };

            foreach (var (component, level) in readings)
            {
                // 0, -1 y null también significan "no se pudo leer": se conserva el valor anterior
                if (level is not (> 0 and <= 100)) continue;

                var key = $"{status.Ip}|{component}";
                if (levels.TryGetValue(key, out var previous) && level - previous >= MinimumIncrease)
                {
                    detections.Add(JsonSerializer.Serialize(new
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        Time = status.UpdatedAt,
                        status.Printer,
                        status.Ip,
                        Model = model,
                        Component = component,
                        PreviousLevel = previous,
                        NewLevel = level.Value
                    }));
                }
                levels[key] = level.Value;
            }
        }

        if (detections.Count > 0) File.AppendAllLines(AppPaths.Detections, detections);
        File.WriteAllText(AppPaths.Levels, JsonSerializer.Serialize(levels));
        return detections.Count;
    }
}
