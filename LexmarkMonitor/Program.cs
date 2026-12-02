using System.Text.Json;
using LexmarkMonitor.Models;
using LexmarkMonitor.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

var builder = Host.CreateApplicationBuilder(args);
AppPaths.Init(builder.Configuration["DataDir"]);
builder.Services.AddHostedService<MonitorImpresorasService>();

using IHost host = builder.Build();

Console.WriteLine($"🚀 Monitor iniciado. Carpeta de datos: {AppPaths.DataDir}");
await host.RunAsync();

public class MonitorImpresorasService : BackgroundService
{
    private const int IntervaloRutinarioSegundos = 300; // 5 minutos

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RealizarMonitoreo();

        int acumulado = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (File.Exists(AppPaths.Trigger))
                {
                    Console.WriteLine("⚡ Señal detectada, actualizando de inmediato...");
                    File.Delete(AppPaths.Trigger);
                    await RealizarMonitoreo();
                    acumulado = 0;
                }

                acumulado += 2;
                if (acumulado >= IntervaloRutinarioSegundos)
                {
                    await RealizarMonitoreo();
                    acumulado = 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error en ciclo de escucha: {ex.Message}");
            }

            try { await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken); }
            catch (TaskCanceledException) { break; }
        }
    }

    private static async Task RealizarMonitoreo()
    {
        if (!File.Exists(AppPaths.Printers)) { Console.WriteLine($"⚠️ No existe {AppPaths.Printers}"); return; }

        var jsonContent = await File.ReadAllTextAsync(AppPaths.Printers);
        var configs = JsonSerializer.Deserialize<List<PrinterConfig>>(jsonContent) ?? new();

        // Todas las impresoras en paralelo: una caída no retrasa a las demás
        var results = (await Task.WhenAll(configs.Select(Consultar))).ToList();

        var json = JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(AppPaths.Dashboard + ".tmp", json);
        File.Move(AppPaths.Dashboard + ".tmp", AppPaths.Dashboard, overwrite: true);

        // Historial de contadores (permite calcular páginas por día/mes)
        var lines = results.Where(r => r.TotalPages.HasValue).Select(r =>
            JsonSerializer.Serialize(new { Time = r.UpdatedAt, r.Printer, r.Ip, Total = r.TotalPages })).ToList();
        if (lines.Count > 0) await File.AppendAllLinesAsync(AppPaths.Counters, lines);

        // Cambios de componentes (subida de nivel)
        try
        {
            var changes = ComponentChangeDetector.Detect(configs, results);
            if (changes > 0) Console.WriteLine($"🧩 {changes} cambios de componentes por confirmar.");
        }
        catch (Exception ex) { Console.WriteLine($"⚠️ Cambios de componentes: {ex.Message}"); }

        // Impresiones por usuario (servidor de impresión Windows)
        try
        {
            var n = PrintJobCollector.Collect(configs);
            if (n > 0) Console.WriteLine($"🧾 {n} trabajos de impresión registrados.");
        }
        catch (Exception ex) { Console.WriteLine($"⚠️ Trabajos por usuario: {ex.Message}"); }
    }

    private static async Task<PrinterStatus> Consultar(PrinterConfig config)
    {
        try
        {
            var status = await PrinterClientFactory.Create(config).GetStatusAsync();
            status.Floor = config.Floor;
            status.TotalPages = await SnmpPageCounter.ReadAsync(config.Ip)
                ?? await PageCounterReader.ReadAsync(config.Ip);
            return status;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error en {config.Name}: {ex.Message}");
            return new PrinterStatus { Printer = config.Name, Ip = config.Ip, Floor = config.Floor, UpdatedAt = DateTime.Now, WasteToner = "Error" };
        }
    }
}
