namespace LexmarkDashboard.Models;

public static class Components
{
    public static readonly IReadOnlyDictionary<string, string> Names = new Dictionary<string, string>
    {
        ["Black"] = "Tóner negro",
        ["Cyan"] = "Tóner cian",
        ["Magenta"] = "Tóner magenta",
        ["Yellow"] = "Tóner amarillo",
        ["Fuser"] = "Fusor / kit de mantenimiento",
        ["BlackImageUnit"] = "Unidad de imagen negra",
        ["ColorImageKit"] = "Kit de imagen de color",
        ["TransferModule"] = "Módulo de transferencia",
        ["WasteToner"] = "Contenedor de desecho",
        ["Other"] = "Otro repuesto"
    };

    public static string Name(string key) => Names.TryGetValue(key, out var n) ? n : key;
}

/// <summary>Cambio detectado por el Monitor, pendiente de confirmación.</summary>
public class Detection
{
    public string Id { get; set; } = "";
    public DateTime Time { get; set; }
    public string Printer { get; set; } = "";
    public string Ip { get; set; } = "";
    public string Model { get; set; } = "";
    public string Component { get; set; } = "";
    /// <summary>Se toma de la impresora configurada, no del Monitor.</summary>
    public string Company { get; set; } = "";
    public int PreviousLevel { get; set; }
    public int NewLevel { get; set; }
}

/// <summary>Componente usado en un equipo (o detección descartada).</summary>
public class Movement
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string? DetectionId { get; set; }
    public bool Discarded { get; set; }
    public DateTime Date { get; set; }
    public string Printer { get; set; } = "";
    public string Ip { get; set; } = "";
    public string Model { get; set; } = "";
    public string Component { get; set; } = "";
    public string Company { get; set; } = "";
    public string PurchaseId { get; set; } = "";
    public string ItemName { get; set; } = "";
    public string Supplier { get; set; } = "";
    public decimal UnitCost { get; set; }

    /// <summary>Empresa que prestó la unidad; null si salió del stock propio.</summary>
    public string? LentBy { get; set; }
    public DateTime? SettledOn { get; set; }
    /// <summary>Lote propio con el que se devolvió la unidad; null si se saldó de otra forma.</summary>
    public string? ReturnPurchaseId { get; set; }
    public string? ReturnItemName { get; set; }
}

public record StockLine(string Company, string Model, string Component, string PurchaseId, string ItemName,
    string Supplier, DateTime PurchaseDate, decimal UnitCost, int Available);

public class ComponentsViewModel
{
    public List<Detection> Pending { get; set; } = new();
    public List<StockLine> Stock { get; set; } = new();
    /// <summary>Sin filtrar, para saber quién puede prestar.</summary>
    public List<StockLine> AllStock { get; set; } = new();
    public List<Movement> History { get; set; } = new();
    public List<PrinterConfig> Printers { get; set; } = new();
    public List<string> Companies { get; set; } = new();
    public string? Company { get; set; }
}
