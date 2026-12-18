using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ECommerce.Api.Configuration;

public static class RateLimitPolicies
{
    public const string Login = "login";
    public const string Register = "register";
    public const string Refresh = "refresh";
    public const string Coupon = "coupon";
    public const string UserWrite = "user-write";
}

public static class RateLimitingExtensions
{
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    context.HttpContext.Response.Headers["Retry-After"] =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();

                await context.HttpContext.Response.WriteAsJsonAsync(
                    new { message = "Cok fazla istek gonderdiniz. Lutfen biraz bekleyip tekrar deneyin." },
                    cancellationToken);
            };

            // Limitleri buradan degistirebilirsiniz: (izin verilen istek sayisi, sure)
            options.AddPolicy(RateLimitPolicies.Login, ctx => ByIp(ctx, RateLimitPolicies.Login, 30, TimeSpan.FromMinutes(15)));
            options.AddPolicy(RateLimitPolicies.Register, ctx => ByIp(ctx, RateLimitPolicies.Register, 10, TimeSpan.FromHours(1)));
            options.AddPolicy(RateLimitPolicies.Refresh, ctx => ByIp(ctx, RateLimitPolicies.Refresh, 60, TimeSpan.FromMinutes(1)));
            options.AddPolicy(RateLimitPolicies.Coupon, ctx => ByIp(ctx, RateLimitPolicies.Coupon, 20, TimeSpan.FromMinutes(1)));
            options.AddPolicy(RateLimitPolicies.UserWrite, ctx => ByUser(ctx, RateLimitPolicies.UserWrite, 20, TimeSpan.FromMinutes(1)));
        });
        return services;
    }

    private static RateLimitPartition<string> ByIp(HttpContext ctx, string policy, int permit, TimeSpan window) =>
        Fixed($"{policy}:ip:{ClientIp(ctx)}", permit, window);

    private static RateLimitPartition<string> ByUser(HttpContext ctx, string policy, int permit, TimeSpan window)
    {
        var userId = ctx.User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? ctx.User.FindFirst("sub")?.Value;
        return Fixed(userId is null ? $"{policy}:ip:{ClientIp(ctx)}" : $"{policy}:user:{userId}", permit, window);
    }

    private static RateLimitPartition<string> Fixed(string key, int permit, TimeSpan window) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permit,
            Window = window,
            QueueLimit = 0
        });

    // Render, istekleri Cloudflare uzerinden aldigi icin gercek IP CF-Connecting-IP basligindadir.
    private static string ClientIp(HttpContext ctx)
    {
        var ip = ctx.Request.Headers["CF-Connecting-IP"].FirstOrDefault()
                 ?? ctx.Connection.RemoteIpAddress?.ToString()
                 ?? "unknown";
        return ip.Length > 64 ? ip[..64] : ip;
    }
}
