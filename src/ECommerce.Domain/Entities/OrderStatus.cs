namespace ECommerce.Domain.Entities;

public static class OrderStatus
{
    public const string Preparing = "preparing";
    public const string Shipped = "shipped";
    public const string Delivered = "delivered";
    public const string Cancelled = "cancelled";
    public const string ReturnRequested = "return_requested";

    public static readonly string[] All =
        { Preparing, Shipped, Delivered, Cancelled, ReturnRequested };
}
