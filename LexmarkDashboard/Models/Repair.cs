namespace LexmarkDashboard.Models;

public class Repair
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string PrinterName { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Now;
    public string Problem { get; set; } = "";
    public string Solution { get; set; } = "";
    public string Technician { get; set; } = "";
    public decimal Cost { get; set; }
    public string Status { get; set; } = "Abierta";   // Abierta | En proceso | Cerrada
    public string? DocumentFile { get; set; }
}
