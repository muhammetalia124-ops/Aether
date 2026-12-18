using ECommerce.Application.Interfaces;
using ECommerce.Application.Services;
using ECommerce.Infrastructure.Auth;
using ECommerce.Infrastructure.Persistence;
using ECommerce.Infrastructure.Persistence.Repositories;
using ECommerce.Infrastructure.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ECommerce.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ECommerceDbContext>(options =>
            options.UseNpgsql(DatabaseConnection.Build(configuration))
                .UseSnakeCaseNamingConvention());

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IReviewRepository, ReviewRepository>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<IBannerRepository, BannerRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        var paymentProvider = configuration["PAYMENT_PROVIDER"]?.Trim().ToLowerInvariant();
        var liveKeysPresent = !string.IsNullOrWhiteSpace(configuration["PAYMENT_API_KEY"]) &&
                              !string.IsNullOrWhiteSpace(configuration["PAYMENT_SECRET_KEY"]);
        if ((paymentProvider is "iyzico" or "stripe") && liveKeysPresent)
            services.AddScoped<IPaymentService, LivePaymentService>();
        else
            services.AddScoped<IPaymentService>(sp =>
            {
                if (!string.IsNullOrWhiteSpace(paymentProvider) && paymentProvider != "test")
                    sp.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>()
                        .CreateLogger("PaymentConfiguration")
                        .LogWarning("Ödeme sağlayıcısı veya anahtarları eksik. Test ödeme modu kullanılacak.");
                return new TestPaymentService();
            });

        services.AddSingleton<IJwtService, JwtService>();
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddSingleton<IAttemptTracker, AttemptTracker>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IReviewService, ReviewService>();
        services.AddScoped<IBannerService, BannerService>();
        services.AddScoped<ICouponService, CouponService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IAdminService, AdminService>();
        services.AddScoped<ICourierService, CourierService>();

        return services;
    }
}
