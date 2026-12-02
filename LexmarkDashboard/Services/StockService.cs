using System.Text.Json;
using LexmarkDashboard.Models;

namespace LexmarkDashboard.Services;

/// <summary>Stock = unidades compradas menos unidades usadas (movements.json).</summary>
public static class StockService
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>Evita que dos confirmaciones simultáneas descuenten la misma unidad.</summary>
    public static readonly object Sync = new();

    private static List<T> Load<T>(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<List<T>>(File.ReadAllText(path)) ?? new() : new();

    public static List<PrinterConfig> Printers() => Load<PrinterConfig>(AppPaths.Printers);
    public static List<SuppliesPurchase> Purchases() => Load<SuppliesPurchase>(AppPaths.Supplies);
    public static List<Movement> Movements() => Load<Movement>(AppPaths.Movements);

    public static void SavePurchases(List<SuppliesPurchase> list) =>
        File.WriteAllText(AppPaths.Supplies, JsonSerializer.Serialize(list, Indented));

    public static void SaveMovements(List<Movement> list) =>
        File.WriteAllText(AppPaths.Movements, JsonSerializer.Serialize(list, Indented));

    /// <summary>Empresas ya cargadas en impresoras o compras.</summary>
    public static List<string> Companies() =>
        Printers().Select(p => p.Company).Concat(Purchases().Select(p => p.Company))
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(c => c).ToList();

    public static bool SameCompany(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    public static List<Detection> Pending()
    {
        if (!File.Exists(AppPaths.Detections)) return new();
        var done = Movements().Select(m => m.DetectionId).ToHashSet();
        var list = new List<Detection>();
        // FileShare.ReadWrite: el monitor puede estar escribiendo
        using var fs = new FileStream(AppPaths.Detections, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(fs);
        while (reader.ReadLine() is { } line)
        {
            try
            {
                var d = JsonSerializer.Deserialize<Detection>(line);
                if (d != null && !done.Contains(d.Id)) list.Add(d);
            }
            catch (JsonException) { /* línea incompleta */ }
        }
        var printers = Printers();
        foreach (var d in list) d.Company = printers.FirstOrDefault(p => p.Ip == d.Ip)?.Company ?? "";
        return list.OrderBy(d => d.Time).ToList();
    }

    /// <summary>Salda un préstamo; con returnUnit devuelve una unidad del stock propio.</summary>
    public static bool TrySettle(string movementId, bool returnUnit)
    {
        var list = Movements();
        var loan = list.FirstOrDefault(m => m.Id == movementId && m.LentBy != null && m.SettledOn == null);
        if (loan == null) return false;

        if (returnUnit)
        {
            var lot = OldestLot(loan.Company, loan.Model, loan.Component);
            if (lot == null) return false;
            loan.ReturnPurchaseId = lot.PurchaseId;
            loan.ReturnItemName = lot.ItemName;
        }
        loan.SettledOn = DateTime.Now;
        SaveMovements(list);
        return true;
    }

    /// <summary>Lotes con unidades disponibles, del más antiguo al más nuevo.</summary>
    public static List<StockLine> Stock()
    {
        // Un préstamo devuelto libera la unidad del que prestó y consume una del que la recibió
        var used = Movements().Where(m => !m.Discarded)
            .Select(m => m.ReturnPurchaseId == null
                ? (m.PurchaseId, m.ItemName, m.Component)
                : (PurchaseId: m.ReturnPurchaseId, ItemName: m.ReturnItemName!, m.Component))
            .GroupBy(key => key)
            .ToDictionary(g => g.Key, g => g.Count());

        return Purchases()
            .Where(p => !string.IsNullOrWhiteSpace(p.Company))
            .SelectMany(p => p.Items.Where(i => !string.IsNullOrEmpty(i.Component))
                .GroupBy(i => (i.ItemName, i.Component))
                .Select(g => new StockLine(p.Company, p.Model, g.Key.Component, p.Id, g.Key.ItemName, p.Supplier,
                    p.PurchaseDate, g.First().UnitCost,
                    g.Sum(i => i.Quantity) - used.GetValueOrDefault((p.Id, g.Key.ItemName, g.Key.Component)))))
            .Where(s => s.Available > 0)
            .OrderBy(s => s.PurchaseDate)
            .ToList();
    }

    private static StockLine? OldestLot(string company, string model, string component) =>
        Stock().FirstOrDefault(s => SameCompany(s.Company, company) && s.Model == model && s.Component == component);

    /// <summary>
    /// Descuenta una unidad del lote más antiguo de la empresa del equipo. Con lender, la toma
    /// prestada de esa empresa, solo si la propia no tiene stock. Devuelve false si no se puede.
    /// </summary>
    public static bool TryUse(Movement movement, string? lender = null)
    {
        var lot = OldestLot(movement.Company, movement.Model, movement.Component);
        if (!string.IsNullOrWhiteSpace(lender))
        {
            if (lot != null) return false;
            lot = OldestLot(lender, movement.Model, movement.Component);
            movement.LentBy = lot?.Company;
        }
        if (lot == null) return false;

        movement.PurchaseId = lot.PurchaseId;
        movement.ItemName = lot.ItemName;
        movement.Supplier = lot.Supplier;
        movement.UnitCost = lot.UnitCost;

        var list = Movements();
        list.Add(movement);
        SaveMovements(list);
        return true;
    }
}
