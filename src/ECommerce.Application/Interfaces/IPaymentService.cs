namespace ECommerce.Application.Interfaces;

public record PaymentResult(bool Success, string Reference, string Message, string Mode);

public interface IPaymentService
{
    string Mode { get; }
    string Provider { get; }
    Task<PaymentResult> ChargeAsync(decimal amount, string currency, Guid userId);
}
