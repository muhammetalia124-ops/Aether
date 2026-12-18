namespace ECommerce.Application.DTOs;

public record RegisterDto(string Email, string Password, string FullName, string? Address, string? Phone);
public record LoginDto(string Email, string Password);
public record AuthResponseDto(string AccessToken, string RefreshToken, UserDto User);
public record UserDto(Guid Id, string Email, string FullName, string Role, string? Address, string? Phone);
public record UpdateProfileDto(string FullName, string? Address, string? Phone);
public record ChangePasswordDto(string CurrentPassword, string NewPassword);
public record RefreshRequestDto(string RefreshToken);

public record CategoryDto(Guid Id, string Name, int ProductCount, string? ImageUrl = null);
public record CreateCategoryDto(string Name, string? ImageUrl = null);

public record ProductImageDto(Guid Id, string Url, bool IsCover, int SortOrder);
public record ProductDto(Guid Id, string Name, string Description, decimal Price, int Stock,
    bool IsFeatured, Guid CategoryId, string CategoryName, DateTime CreatedAt,
    double AverageRating, int ReviewCount, List<ProductImageDto> Images);
public record ProductDetailDto(Guid Id, string Name, string Description, decimal Price, int Stock,
    bool IsFeatured, Guid CategoryId, string CategoryName, double AverageRating, int ReviewCount,
    List<ProductImageDto> Images, List<ReviewDto> Reviews);
public record ProductListResult(List<ProductDto> Items, int TotalCount);
public record ProductQueryDto(Guid? CategoryId, decimal? MinPrice, decimal? MaxPrice,
    bool? InStockOnly, string? Sort, string? Search, bool Featured, int Page, int PageSize);
public record CreateProductDto(string Name, string Description, decimal Price, int Stock,
    bool IsFeatured, Guid CategoryId, List<CreateProductImageDto> Images);
public record CreateProductImageDto(string Url, bool IsCover, int SortOrder);
public record UpdateProductDto(string Name, string Description, decimal Price, int Stock,
    bool IsFeatured, Guid CategoryId, bool IsActive, List<CreateProductImageDto> Images);
public record QuickUpdateProductDto(decimal Price, int Stock);

public record ReviewDto(Guid Id, Guid ProductId, Guid UserId, string UserName, int Rating,
    string Comment, DateTime CreatedAt, DateTime? UpdatedAt = null);
public record CreateReviewDto(int Rating, string Comment);
public record UpdateReviewDto(int Rating, string Comment);
public record CourierDto(Guid Id, string FullName, string Email, bool IsActive);
public record SaveCourierDto(string FullName, string Email, string? Password, bool IsActive);
public record ShipOrderDto(Guid? CourierId, string? TrackingCompany, string? TrackingNumber, string? DeliveryNote);
public record CourierOrderDto(Guid Id, string OrderNumber, string RecipientName, string Phone, string ShippingAddress, string? DeliveryNote, string? TrackingCompany, string? TrackingNumber);

public record BannerDto(Guid Id, string Title, string? Subtitle, string ImageUrl,
    string? LinkUrl, bool IsActive, int SortOrder);
public record SaveBannerDto(string Title, string? Subtitle, string ImageUrl, string? LinkUrl,
    bool IsActive, int SortOrder);

public record CouponDto(Guid Id, string Code, string DiscountType, decimal Value,
    decimal MinCartTotal, DateTime? ExpiresAt, bool IsActive, Guid? CategoryId, string? CategoryName);
public record SaveCouponDto(string Code, string DiscountType, decimal Value,
    decimal MinCartTotal, DateTime? ExpiresAt, bool IsActive, Guid? CategoryId = null);

public record CartItemDto(Guid ProductId, string Name, decimal Price, int Quantity,
    string? ImageUrl, int Stock);
public record CouponPreviewDto(decimal Discount, string Code, string Message, bool Valid);
public record CouponItemRequestDto(Guid ProductId, int Quantity);

public record OrderItemDto(Guid Id, Guid ProductId, string ProductName, string? ImageUrl,
    decimal UnitPrice, int Quantity, decimal LineTotal);
public record OrderDto(Guid Id, string Status, decimal SubTotal, decimal Discount, decimal Total,
    string? CouponCode, string ShippingAddress, string? TrackingCompany, string? TrackingNumber,
    DateTime CreatedAt, List<OrderItemDto> Items, string CustomerEmail, string CustomerName, string? PaymentProvider = null, string? PaymentReference = null, string? ShippingName = null, string? ShippingPhone = null);
public record AdminOrderDto(Guid Id, string Status, decimal SubTotal, decimal Discount, decimal Total, string? CouponCode,
    string ShippingAddress, string? ShippingName, string? ShippingPhone, string? TrackingCompany, string? TrackingNumber,
    string? CourierName, string? DeliveryNote, DateTime? ShippedAt, DateTime? DeliveredAt, DateTime CreatedAt,
    List<OrderItemDto> Items, string CustomerEmail, string CustomerName, string? PaymentProvider, string? PaymentReference);
public record CreateOrderDto(List<OrderItemRequestDto> Items, string? CouponCode, string? ShippingAddress, string? ShippingName = null, string? ShippingPhone = null);
public record OrderItemRequestDto(Guid ProductId, int Quantity);
public record UpdateOrderStatusDto(string Status, string? TrackingCompany, string? TrackingNumber);

public record AdminStatsDto(int ProductCount, int LowStockCount, int OrderCount,
    int PendingOrderCount, int UserCount, decimal TotalRevenue, List<LowStockProductDto> LowStockProducts);
public record LowStockProductDto(Guid Id, string Name, int Stock);
