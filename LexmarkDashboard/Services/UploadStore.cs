namespace LexmarkDashboard.Services;

/// <summary>Guarda adjuntos (facturas, informes) en la carpeta de datos y los sirve por /files.</summary>
public static class UploadStore
{
    public static async Task<string> SaveAsync(IFormFile file, string folder)
    {
        var dir = Path.Combine(AppPaths.Uploads, folder);
        Directory.CreateDirectory(dir);
        var name = $"{Guid.NewGuid().ToString("N")[..6]}_{Path.GetFileName(file.FileName)}";
        await using var fs = new FileStream(Path.Combine(dir, name), FileMode.Create);
        await file.CopyToAsync(fs);
        return $"/files/{folder}/{name}";
    }
}
