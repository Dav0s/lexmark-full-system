using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using LexmarkDashboard.Models;
using LexmarkDashboard.Services;

namespace LexmarkDashboard.Controllers;

public class RepairsController : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.Printers = (await LoadPrintersAsync()).Select(p => p.Name).ToList();
        return View((await LoadAsync()).OrderByDescending(r => r.Date).ToList());
    }

    [HttpPost]
    public async Task<IActionResult> Add(Repair repair, IFormFile? document)
    {
        if (string.IsNullOrWhiteSpace(repair.PrinterName) || string.IsNullOrWhiteSpace(repair.Problem))
        {
            TempData["ErrorMessage"] = "❌ Indica la impresora y el problema.";
            return RedirectToAction(nameof(Index));
        }
        repair.Id = Guid.NewGuid().ToString("N")[..8];
        if (document is { Length: > 0 }) repair.DocumentFile = await UploadStore.SaveAsync(document, "repairs");

        var list = await LoadAsync();
        list.Add(repair);
        await SaveAsync(list);
        TempData["SuccessMessage"] = "✅ Reparación registrada.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Close(string id, string? solution, decimal? cost)
    {
        var list = await LoadAsync();
        var r = list.FirstOrDefault(x => x.Id == id);
        if (r != null)
        {
            r.Status = "Cerrada";
            if (!string.IsNullOrWhiteSpace(solution)) r.Solution = solution;
            if (cost.HasValue) r.Cost = cost.Value;
            await SaveAsync(list);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        var list = await LoadAsync();
        if (list.RemoveAll(x => x.Id == id) > 0) await SaveAsync(list);
        return RedirectToAction(nameof(Index));
    }

    private static async Task<List<PrinterConfig>> LoadPrintersAsync() =>
        System.IO.File.Exists(AppPaths.Printers)
            ? JsonSerializer.Deserialize<List<PrinterConfig>>(await System.IO.File.ReadAllTextAsync(AppPaths.Printers)) ?? new()
            : new();

    private static async Task<List<Repair>> LoadAsync() =>
        System.IO.File.Exists(AppPaths.Repairs)
            ? JsonSerializer.Deserialize<List<Repair>>(await System.IO.File.ReadAllTextAsync(AppPaths.Repairs)) ?? new()
            : new();

    private static Task SaveAsync(List<Repair> l) =>
        System.IO.File.WriteAllTextAsync(AppPaths.Repairs, JsonSerializer.Serialize(l, new JsonSerializerOptions { WriteIndented = true }));
}
