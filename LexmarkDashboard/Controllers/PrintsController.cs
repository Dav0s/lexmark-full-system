using Microsoft.AspNetCore.Mvc;
using LexmarkDashboard.Services;

namespace LexmarkDashboard.Controllers;

public class PrintsController : Controller
{
    private static (DateTime from, DateTime to) Range(DateTime? from, DateTime? to)
    {
        var t = to ?? DateTime.Today;
        return (from ?? new DateTime(t.Year, t.Month, 1), t);
    }

    [HttpGet]
    public IActionResult Index(DateTime? from, DateTime? to, string? user, string? printer)
    {
        var (f, t) = Range(from, to);
        return View(new PrintStatsService().Build(f, t, user, printer));
    }

    [HttpGet]
    public IActionResult Export(DateTime? from, DateTime? to, string? user, string? printer)
    {
        var (f, t) = Range(from, to);
        var csv = PrintStatsService.ToCsv(PrintStatsService.Filter(f, t, user, printer));
        var bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(System.Text.Encoding.UTF8.GetBytes(csv)).ToArray();
        return File(bytes, "text/csv", $"Impresiones_{f:yyyyMMdd}_{t:yyyyMMdd}.csv");
    }

    [HttpPost]
    public IActionResult Import(IFormFile? file, string? printer)
    {
        if (file == null || file.Length == 0) { TempData["ErrorMessage"] = "❌ Selecciona un archivo CSV."; return RedirectToAction(nameof(Index)); }
        try
        {
            using var s = file.OpenReadStream();
            var (added, skipped) = PrintStatsService.ImportCsv(s, string.IsNullOrWhiteSpace(printer) ? "Desconocida" : printer);
            TempData["SuccessMessage"] = $"✅ {added} trabajos importados ({skipped} omitidos/duplicados).";
        }
        catch (Exception ex) { TempData["ErrorMessage"] = $"❌ {ex.Message}"; }
        return RedirectToAction(nameof(Index));
    }
}
