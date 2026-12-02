namespace LexmarkDashboard.Models;

public class PrinterConfig
{
    public string Name { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Ip { get; set; } = string.Empty;
    public string Floor { get; set; } = string.Empty;
    /// <summary>Empresa del grupo dueña del equipo; define de qué stock se descuenta.</summary>
    public string Company { get; set; } = string.Empty;
}