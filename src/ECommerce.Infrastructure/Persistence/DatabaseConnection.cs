using Microsoft.Extensions.Configuration;
using Npgsql;

namespace ECommerce.Infrastructure.Persistence;

public static class DatabaseConnection
{
    private static readonly string[] RequiredKeys = { "DB_HOST", "DB_NAME", "DB_USER", "DB_PASSWORD" };

    public static string Build(IConfiguration configuration)
    {
        var missing = RequiredKeys.Where(k => string.IsNullOrWhiteSpace(configuration[k])).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException(
                $"Veritabani ayarlari eksik: {string.Join(", ", missing)}. " +
                ".env dosyasini .env.example'a gore doldurun.");

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = configuration["DB_HOST"]!.Trim(),
            Port = int.TryParse(configuration["DB_PORT"], out var port) ? port : 5432,
            Database = configuration["DB_NAME"]!.Trim(),
            Username = configuration["DB_USER"]!.Trim(),
            Password = configuration["DB_PASSWORD"]
        };

        if (Enum.TryParse<SslMode>(configuration["DB_SSL_MODE"], ignoreCase: true, out var sslMode))
            builder.SslMode = sslMode;

        if (bool.TryParse(configuration["DB_TRUST_SERVER_CERTIFICATE"], out var trustServerCertificate))
            builder.TrustServerCertificate = trustServerCertificate;

        return builder.ConnectionString;
    }
}
