namespace LexmarkDashboard.Models;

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

public class PrintStatsViewModel
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public string? User { get; set; }
    public string? Printer { get; set; }
    public List<string> AllPrinters { get; set; } = new();
    public int TotalPages { get; set; }
    public int TotalJobs { get; set; }
    public List<(string Name, int Pages, int Jobs)> ByUser { get; set; } = new();
    public List<(string Name, int Pages, int Jobs)> ByPrinter { get; set; } = new();
    public List<(DateTime Day, int Pages)> ByDay { get; set; } = new();
    public List<(string Printer, long Start, long End, long Delta)> DeviceCounters { get; set; } = new();
    public List<PrintJob> Recent { get; set; } = new();
}
