using System.Globalization;
using LexmarkDashboard.Models;
using LexmarkDashboard.Services;
using Microsoft.AspNetCore.Mvc;

namespace LexmarkDashboard.Controllers;

[AutoValidateAntiforgeryToken]
public class ComponentsController : Controller
{
    [HttpGet]
    public IActionResult Index(string? company)
    {
        bool Visible(string c) => string.IsNullOrEmpty(company) || StockService.SameCompany(c, company);
        var stock = StockService.Stock();
        return View(new ComponentsViewModel
        {
            Company = company,
            Companies = StockService.Companies(),
            Pending = StockService.Pending().Where(d => Visible(d.Company)).ToList(),
            Stock = stock.Where(s => Visible(s.Company)).ToList(),
            AllStock = stock,
            History = StockService.Movements().Where(m => !m.Discarded && (Visible(m.Company) || Visible(m.LentBy ?? "-")))
                .OrderByDescending(m => m.Date).ToList(),
            Printers = StockService.Printers()
        });
    }

    [HttpPost]
    public IActionResult Confirm(string detectionId)
    {
        lock (StockService.Sync)
        {
            var d = StockService.Pending().FirstOrDefault(x => x.Id == detectionId);
            if (d == null) return Fail("El cambio ya no está pendiente.");
            return Use(FromDetection(d));
        }
    }

    [HttpPost]
    public IActionResult Discard(string detectionId)
    {
        lock (StockService.Sync)
        {
            var d = StockService.Pending().FirstOrDefault(x => x.Id == detectionId);
            if (d == null) return Fail("El cambio ya no está pendiente.");
            var movement = FromDetection(d);
            movement.Discarded = true;
            var list = StockService.Movements();
            list.Add(movement);
            StockService.SaveMovements(list);
            return Ok("Detección descartada. No se descontó stock.");
        }
    }

    /// <summary>Confirma un cambio usando stock de otra empresa del grupo.</summary>
    [HttpPost]
    public IActionResult Borrow(string detectionId, string lender)
    {
        lock (StockService.Sync)
        {
            var d = StockService.Pending().FirstOrDefault(x => x.Id == detectionId);
            if (d == null) return Fail("El cambio ya no está pendiente.");
            if (string.IsNullOrWhiteSpace(d.Company) || string.IsNullOrWhiteSpace(lender))
                return Fail("Indica la empresa del equipo y la que presta.");

            return StockService.TryUse(FromDetection(d), lender)
                ? Ok($"✅ {Components.Name(d.Component)} en {d.Printer}: {lender} presta a {d.Company}.")
                : Fail($"No se puede pedir prestado: {d.Company} tiene stock propio o {lender} no tiene.");
        }
    }

    [HttpPost]
    public IActionResult Settle(string id, bool returnUnit)
    {
        lock (StockService.Sync)
        {
            return StockService.TrySettle(id, returnUnit)
                ? Ok(returnUnit ? "✅ Unidad devuelta. Préstamo saldado." : "✅ Préstamo saldado sin mover stock.")
                : Fail("No se pudo saldar: para devolver la unidad necesitas stock propio de ese insumo.");
        }
    }

    /// <summary>Cambio que el Monitor no detectó.</summary>
    [HttpPost]
    public IActionResult Manual(string ip, string component, DateTime date)
    {
        var printer = StockService.Printers().FirstOrDefault(p => p.Ip == ip);
        if (printer == null || !Components.Names.ContainsKey(component ?? "")) return Fail("Selecciona impresora y componente.");

        lock (StockService.Sync)
        {
            return Use(new Movement
            {
                Date = date == default ? DateTime.Now : date,
                Printer = printer.Name, Ip = printer.Ip, Model = printer.Model, Company = printer.Company, Component = component!
            });
        }
    }

    /// <summary>Alta del insumo cuando no hay stock; si viene de una detección, la confirma.</summary>
    [HttpPost]
    public async Task<IActionResult> Register(string company, string model, string component, string itemName, string supplier,
        DateTime purchaseDate, int quantity, string? unitCost, string? detectionId, IFormFile? invoiceFile)
    {
        // El campo numérico del navegador usa punto decimal, sin importar la región del servidor
        if (!decimal.TryParse(unitCost, NumberStyles.Number, CultureInfo.InvariantCulture, out var cost)) cost = 0;

        if (string.IsNullOrWhiteSpace(company) || string.IsNullOrWhiteSpace(model) || !Components.Names.ContainsKey(component ?? "") ||
            string.IsNullOrWhiteSpace(itemName) || string.IsNullOrWhiteSpace(supplier) || quantity < 1 || cost < 0)
            return Fail("Completa empresa, insumo, proveedor y cantidad.");

        var purchase = new SuppliesPurchase
        {
            Company = company.Trim(),
            Model = model,
            Supplier = supplier.Trim(),
            PurchaseDate = purchaseDate == default ? DateTime.Today : purchaseDate,
            Items = { new SupplyItem { ItemName = itemName.Trim(), Component = component!, Quantity = quantity, UnitCost = cost } }
        };
        if (invoiceFile is { Length: > 0 }) purchase.InvoiceFile = await UploadStore.SaveAsync(invoiceFile, "invoices");

        lock (StockService.Sync)
        {
            var purchases = StockService.Purchases();
            purchases.Add(purchase);
            StockService.SavePurchases(purchases);

            var detection = StockService.Pending().FirstOrDefault(x => x.Id == detectionId);
            return detection == null ? Ok("Insumo registrado en stock.") : Use(FromDetection(detection));
        }
    }

    /// <summary>Anula un uso: la unidad vuelve al stock y la detección queda pendiente.</summary>
    [HttpPost]
    public IActionResult Undo(string id)
    {
        lock (StockService.Sync)
        {
            var list = StockService.Movements();
            if (list.RemoveAll(m => m.Id == id) == 0) return Fail("Registro no encontrado.");
            StockService.SaveMovements(list);
            return Ok("Uso anulado. La unidad volvió al stock.");
        }
    }

    private static Movement FromDetection(Detection d) => new()
    {
        DetectionId = d.Id, Date = d.Time, Printer = d.Printer, Ip = d.Ip, Model = d.Model, Company = d.Company, Component = d.Component
    };

    private IActionResult Use(Movement movement) =>
        string.IsNullOrWhiteSpace(movement.Company)
            ? Fail($"Asigna una empresa a {movement.Printer} en Administrar impresoras.")
            : StockService.TryUse(movement)
            ? Ok($"✅ {Components.Name(movement.Component)} en {movement.Printer}: descontado del stock de {movement.Company}.")
            : Fail($"Sin stock de {Components.Name(movement.Component)} para {movement.Model} en {movement.Company}. Registra el insumo primero.");

    private IActionResult Ok(string message)
    {
        TempData["SuccessMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Fail(string message)
    {
        TempData["ErrorMessage"] = "❌ " + message;
        return RedirectToAction(nameof(Index));
    }
}
