using LexmarkMonitor.Models;

namespace LexmarkMonitor.Services;

public static class PrinterClientFactory
{
    public static IPrinterClient Create(PrinterConfig c) =>
        c.Model.Equals("MX511de", StringComparison.OrdinalIgnoreCase)
            ? new LexmarkMx511Client(c.Name, c.Ip)
            : new LexmarkClient(c.Name, c.Ip);
}
