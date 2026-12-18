namespace ECommerce.Api.Configuration;

/// <summary>
/// .env dosyasini okuyup ortam degiskeni olarak yukler.
/// WebApplication.CreateBuilder'dan ONCE cagrilmalidir.
/// Gercek ortam degiskenleri (sunucu paneli vb.) her zaman .env'nin onune gecer.
/// </summary>
public static class DotEnv
{
    public static void Load()
    {
        var path = FindEnvFile();
        if (path is null) return;

        foreach (var rawLine in File.ReadAllLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;
            if (line.StartsWith("export ", StringComparison.Ordinal)) line = line[7..].TrimStart();

            var separator = line.IndexOf('=');
            if (separator <= 0) continue;

            var key = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();

            if (value.Length >= 2 &&
                ((value[0] == '"' && value[^1] == '"') || (value[0] == '\'' && value[^1] == '\'')))
            {
                value = value[1..^1];
            }

            if (Environment.GetEnvironmentVariable(key) is null)
                Environment.SetEnvironmentVariable(key, value);
        }
    }

    private static string? FindEnvFile()
    {
        // Calisma klasoru ve ustleri (kok klasorden veya src/ECommerce.Api icinden calistirma)
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, ".env");
            if (File.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }

        // publish klasoru (.env, dll'in yaninda)
        var beside = Path.Combine(AppContext.BaseDirectory, ".env");
        return File.Exists(beside) ? beside : null;
    }
}
