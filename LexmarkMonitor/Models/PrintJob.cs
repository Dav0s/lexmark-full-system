namespace LexmarkMonitor.Models;

public class PrintJob
{
    public string Id { get; set; } = "";
    public DateTime Time { get; set; }
    public string User { get; set; } = "";
    public string Document { get; set; } = "";
    public string Printer { get; set; } = "";
    public string Ip { get; set; } = "";
    public int Pages { get; set; }
    public string Source { get; set; } = "";
}
