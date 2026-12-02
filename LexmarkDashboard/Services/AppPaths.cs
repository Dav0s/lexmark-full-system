namespace LexmarkDashboard.Services;

/// <summary>Misma carpeta de datos que usa LexmarkMonitor (LEXMARK_DATA_DIR o "DataDir"; por defecto %ProgramData%\LexmarkSystem).</summary>
public static class AppPaths
{
    public static string DataDir { get; private set; } = Default();

    public static void Init(string? configured)
    {
        var env = Environment.GetEnvironmentVariable("LEXMARK_DATA_DIR");
        DataDir = !string.IsNullOrWhiteSpace(env) ? env
                : !string.IsNullOrWhiteSpace(configured) ? configured
                : Default();
        Directory.CreateDirectory(Path.Combine(DataDir, "Logs"));
    }

    private static string Default() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "LexmarkSystem");

    public static string Printers => Path.Combine(DataDir, "printers.json");
    public static string Supplies => Path.Combine(DataDir, "supplies.json");
    public static string Repairs => Path.Combine(DataDir, "repairs.json");
    public static string Trigger => Path.Combine(DataDir, "Logs", "update.trigger");
    public static string Dashboard => Path.Combine(DataDir, "Logs", "dashboard.json");
    public static string Counters => Path.Combine(DataDir, "Logs", "counters.jsonl");
    public static string Jobs => Path.Combine(DataDir, "Logs", "jobs.jsonl");
    public static string Movements => Path.Combine(DataDir, "movements.json");
    public static string Detections => Path.Combine(DataDir, "Logs", "detections.jsonl");
    public static string Uploads => Path.Combine(DataDir, "uploads");
}
