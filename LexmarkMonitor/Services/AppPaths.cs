namespace LexmarkMonitor.Services;

/// <summary>
/// Carpeta de datos compartida entre Monitor y Dashboard.
/// Se configura con la variable de entorno LEXMARK_DATA_DIR o la clave "DataDir" de appsettings.
/// Por defecto: %ProgramData%\LexmarkSystem
/// </summary>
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
    public static string Trigger => Path.Combine(DataDir, "Logs", "update.trigger");
    public static string Dashboard => Path.Combine(DataDir, "Logs", "dashboard.json");
    public static string Counters => Path.Combine(DataDir, "Logs", "counters.jsonl");   // historial de contadores por equipo
    public static string Jobs => Path.Combine(DataDir, "Logs", "jobs.jsonl");           // trabajos de impresion por usuario
    public static string Levels => Path.Combine(DataDir, "Logs", "levels.json");           // ultimo nivel valido por componente
    public static string Detections => Path.Combine(DataDir, "Logs", "detections.jsonl");  // cambios detectados
    public static string JobsState => Path.Combine(DataDir, "Logs", "jobs.state");      // ultimo evento leido
}
