using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using LexmarkDashboard.Models;

namespace LexmarkDashboard.Controllers;

public class PrintersController : Controller
{
    private static string PrintersFile => LexmarkDashboard.Services.AppPaths.Printers;
    private static string TriggerFile => LexmarkDashboard.Services.AppPaths.Trigger;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.Models = GetModels();
        var printers = await LoadPrintersAsync();
        ViewBag.Companies = LexmarkDashboard.Services.StockService.Companies();
        return View(printers);
    }

    [HttpPost]
    public async Task<IActionResult> Index(PrinterConfig printer, string? returnUrl)
    {
        var printers = await LoadPrintersAsync();

        var exists = printers.Any(x => x.Ip.Equals(printer.Ip, StringComparison.OrdinalIgnoreCase));
        
        if (!exists && !string.IsNullOrWhiteSpace(printer.Name) && !string.IsNullOrWhiteSpace(printer.Ip))
        {
            printer.Company = printer.Company?.Trim() ?? "";
            printers.Add(printer);
            await SavePrintersAsync(printers);
            
            // Envío de señal al monitor
            System.IO.File.WriteAllText(TriggerFile, "actualizar");
            
            TempData["SuccessMessage"] = "✅ Impresora agregada. Actualizando...";
        }
        else
        {
            TempData["ErrorMessage"] = "❌ Error: Datos inválidos o IP duplicada.";
        }

        return returnUrl == "Dashboard" ? RedirectToAction("Index", "Home") : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetCompany(string ip, string? company)
    {
        var printers = await LoadPrintersAsync();
        var printer = printers.FirstOrDefault(x => x.Ip.Equals(ip, StringComparison.OrdinalIgnoreCase));
        if (printer != null)
        {
            printer.Company = company?.Trim() ?? "";
            await SavePrintersAsync(printers);
            TempData["SuccessMessage"] = $"✅ Empresa de {printer.Name} actualizada.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeletePrinter(string ip)
    {
        var printers = await LoadPrintersAsync();
        var printerToDelete = printers.FirstOrDefault(x => x.Ip.Equals(ip, StringComparison.OrdinalIgnoreCase));

        if (printerToDelete != null)
        {
            printers.Remove(printerToDelete);
            await SavePrintersAsync(printers);
            
            System.IO.File.WriteAllText(TriggerFile, "eliminado");
            TempData["SuccessMessage"] = "🗑️ Impresora eliminada correctamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    private static List<string> GetModels()
    {
        return new List<string>
        {
            "CX725dhe",
            "CX735adse",
            "MX511de"
        };
    }

    private static async Task<List<PrinterConfig>> LoadPrintersAsync()
    {
        if (!System.IO.File.Exists(PrintersFile)) return new List<PrinterConfig>();
        var json = await System.IO.File.ReadAllTextAsync(PrintersFile);
        return JsonSerializer.Deserialize<List<PrinterConfig>>(json) ?? new List<PrinterConfig>();
    }

    private static async Task SavePrintersAsync(List<PrinterConfig> printers)
    {
        var json = JsonSerializer.Serialize(printers, new JsonSerializerOptions { WriteIndented = true });
        await System.IO.File.WriteAllTextAsync(PrintersFile, json);
    }
}