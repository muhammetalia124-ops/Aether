using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ECommerce.Infrastructure.Persistence;

public static class DbInitializer
{
    private const string DefaultAdminEmail = "admin@shop.com";
    private const string DefaultAdminPassword = "Admin123!";

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<ECommerceDbContext>>();
        var context = scope.ServiceProvider.GetRequiredService<ECommerceDbContext>();

        // Bos veritabaninda tum tablolari kurar; mevcut veritabaninda yalnizca eksik migration'lari uygular.
        var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
        if (pending.Count > 0)
            logger.LogInformation("{Count} migration uygulanacak, veritabani semasi hazirlaniyor...", pending.Count);

        await context.Database.MigrateAsync(cancellationToken);

        if (pending.Count > 0)
            logger.LogInformation("Veritabani semasi hazir.");

        var removedTokens = await context.RefreshTokens
            .Where(t => t.Revoked || t.ExpiresAt <= DateTime.UtcNow)
            .ExecuteDeleteAsync(cancellationToken);
        if (removedTokens > 0)
            logger.LogInformation("{Count} suresi dolmus/iptal edilmis refresh token silindi.", removedTokens);

        await SeedAdminAsync(scope.ServiceProvider, context, logger, cancellationToken);
    }

    private static async Task SeedAdminAsync(
        IServiceProvider services, ECommerceDbContext context, ILogger logger, CancellationToken cancellationToken)
    {
        var configuration = services.GetRequiredService<IConfiguration>();
        var hasher = services.GetRequiredService<IPasswordHasher>();
        var email = (configuration["ADMIN_EMAIL"] ?? DefaultAdminEmail).Trim().ToLowerInvariant();
        var configuredPassword = configuration["ADMIN_PASSWORD"];
        var usingDefaultPassword = string.IsNullOrWhiteSpace(configuredPassword);
        var password = usingDefaultPassword ? DefaultAdminPassword : configuredPassword!;
        var configuredAdmin = await context.Users.FirstOrDefaultAsync(u => u.Email == email && u.Role == "admin", cancellationToken);
        if (configuredAdmin != null)
        {
            if (!usingDefaultPassword && !hasher.Verify(password, configuredAdmin.PasswordHash))
            {
                configuredAdmin.PasswordHash = hasher.Hash(password);
                await context.SaveChangesAsync(cancellationToken);
                logger.LogInformation("ADMIN_EMAIL hesabinin sifresi ortam ayarindan guncellendi.");
            }
            return;
        }
        if (await context.Users.AnyAsync(u => u.Role == "admin", cancellationToken)) return;

        if (await context.Users.AnyAsync(u => u.Email == email, cancellationToken))
        {
            logger.LogWarning("{Email} adresi zaten kayitli ama admin degil; yonetici hesabi olusturulmadi.", email);
            return;
        }

        context.Users.Add(new User
        {
            Email = email,
            PasswordHash = hasher.Hash(password),
            FullName = "Yonetici",
            Role = "admin"
        });
        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Yonetici hesabi olusturuldu: {Email}", email);
        if (usingDefaultPassword)
            logger.LogWarning("ADMIN_PASSWORD tanimli degil, varsayilan sifre kullanildi. " +
                              ".env dosyasinda ADMIN_PASSWORD belirleyin.");
    }
}
