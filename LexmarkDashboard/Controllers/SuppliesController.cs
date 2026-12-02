using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using LexmarkDashboard.Models;

namespace LexmarkDashboard.Controllers;

public class SuppliesController : Controller
{
    private static string SuppliesFile => LexmarkDashboard.Services.AppPaths.Supplies;
    private readonly IWebHostEnvironment _env;

    public SuppliesController(IWebHostEnvironment env)
    {
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var supplies = await LoadSuppliesAsync();
        ViewBag.Models = new List<string> { "CX725dhe", "CX735adse", "MX511de" };
        ViewBag.Companies = LexmarkDashboard.Services.StockService.Companies();
        return View(supplies);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        if (LexmarkDashboard.Services.StockService.Movements().Any(m => !m.Discarded && (m.PurchaseId == id || m.ReturnPurchaseId == id)))
        {
            TempData["ErrorMessage"] = "❌ Esa compra tiene unidades usadas. Anula esos usos en Componentes antes de eliminarla.";
            return RedirectToAction(nameof(Index));
        }

        var supplies = await LoadSuppliesAsync();
        if (supplies.RemoveAll(x => x.Id == id) > 0) await SaveSuppliesAsync(supplies);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Add(SuppliesPurchase supply, List<SupplyItem> items, IFormFile? invoiceFile)
    {
        supply.Items = items?.Where(i => !string.IsNullOrWhiteSpace(i.ItemName)).ToList() ?? new List<SupplyItem>();

        if (string.IsNullOrWhiteSpace(supply.Company) || string.IsNullOrWhiteSpace(supply.Model) || !supply.Items.Any())
        {
            TempData["ErrorMessage"] = "❌ Error: Debes indicar la empresa, el modelo y agregar al menos un insumo.";
            return RedirectToAction(nameof(Index));
        }

        // Procesar archivo adjunto si existe
        if (invoiceFile != null && invoiceFile.Length > 0)
        {
            supply.InvoiceFile = await LexmarkDashboard.Services.UploadStore.SaveAsync(invoiceFile, "invoices");
        }

        var supplies = await LoadSuppliesAsync();
        supplies.Add(supply);
        await SaveSuppliesAsync(supplies);

        TempData["SuccessMessage"] = "✅ Compra e factura adjunta registradas con éxito.";
        return RedirectToAction(nameof(Index));
    }

    private static async Task<List<SuppliesPurchase>> LoadSuppliesAsync()
    {
        if (!System.IO.File.Exists(SuppliesFile)) return new List<SuppliesPurchase>();
        var json = await System.IO.File.ReadAllTextAsync(SuppliesFile);
        return JsonSerializer.Deserialize<List<SuppliesPurchase>>(json) ?? new List<SuppliesPurchase>();
    }

    private static async Task SaveSuppliesAsync(List<SuppliesPurchase> supplies)
    {
        var json = JsonSerializer.Serialize(supplies, new JsonSerializerOptions { WriteIndented = true });
        await System.IO.File.WriteAllTextAsync(SuppliesFile, json);
    }
}