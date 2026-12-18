using ECommerce.Application.Interfaces;

namespace ECommerce.Infrastructure.Payments;

public sealed class TestPaymentService : IPaymentService
{
    public string Mode => "test";
    public string Provider => "test";
    public Task<PaymentResult> ChargeAsync(decimal amount, string currency, Guid userId) =>
        Task.FromResult(new PaymentResult(true, $"TEST-{Guid.NewGuid():N}", "Ödeme Testi Başarılı", "test"));
}

public sealed class LivePaymentService : IPaymentService
{
    public string Mode => "live";
    private readonly string _provider;
    public LivePaymentService(Microsoft.Extensions.Configuration.IConfiguration configuration) => _provider = configuration["PAYMENT_PROVIDER"]?.Trim().ToLowerInvariant() ?? "live";
    public string Provider => _provider;
    public Task<PaymentResult> ChargeAsync(decimal amount, string currency, Guid userId)
    {
        // TODO: Sağlayıcının resmi SDK/API entegrasyonu burada uygulanacak.
        return Task.FromResult(new PaymentResult(false, string.Empty, "Canlı ödeme entegrasyonu henüz tamamlanmadı.", "live"));
    }
}
