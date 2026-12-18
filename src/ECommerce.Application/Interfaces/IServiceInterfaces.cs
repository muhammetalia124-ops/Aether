using ECommerce.Application.DTOs;

namespace ECommerce.Application.Interfaces;

public interface IJwtService
{
    string GenerateAccessToken(Domain.Entities.User user);
    Guid? ValidateTokenGetUserId(string token);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task<AuthResponseDto> CourierLoginAsync(LoginDto dto);
    Task<AuthResponseDto> RefreshAsync(string refreshToken);
    Task LogoutAsync(string refreshToken);
}

public interface IUserService
{
    Task<UserDto> GetProfileAsync(Guid userId);
    Task<UserDto> UpdateProfileAsync(Guid userId, UpdateProfileDto dto);
    Task ChangePasswordAsync(Guid userId, ChangePasswordDto dto);
}

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllAsync();
    Task<CategoryDto> CreateAsync(CreateCategoryDto dto);
    Task DeleteAsync(Guid id);
}

public interface IProductService
{
    Task<ProductListResult> GetListAsync(ProductQueryDto query);
    Task<ProductDetailDto> GetByIdAsync(Guid id);
    Task<ProductDto> CreateAsync(CreateProductDto dto);
    Task<ProductDto> UpdateAsync(Guid id, UpdateProductDto dto);
    Task DeleteAsync(Guid id);
    Task QuickUpdateAsync(Guid id, QuickUpdateProductDto dto);
}

public interface IReviewService
{
    Task CreateAsync(Guid userId, Guid productId, CreateReviewDto dto);
    Task UpdateAsync(Guid userId, Guid reviewId, UpdateReviewDto dto);
    Task DeleteAsync(Guid userId, Guid reviewId, bool isAdmin);
}

public interface IBannerService
{
    Task<List<BannerDto>> GetActiveAsync();
    Task<List<BannerDto>> GetAllAsync();
    Task<BannerDto> CreateAsync(SaveBannerDto dto);
    Task UpdateAsync(Guid id, SaveBannerDto dto);
    Task DeleteAsync(Guid id);
}

public interface ICouponService
{
    Task<List<CouponDto>> GetAllAsync();
    Task<CouponDto> CreateAsync(SaveCouponDto dto);
    Task UpdateAsync(Guid id, SaveCouponDto dto);
    Task DeleteAsync(Guid id);
    Task<CouponPreviewDto> ValidateAsync(string? code, decimal cartTotal, List<CouponItemRequestDto>? items = null);
}

public interface ICartService
{
    Task<List<CartItemDto>> ValidateCartAsync(List<OrderItemRequestDto> items);
}

public interface IOrderService
{
    Task<List<OrderDto>> GetMyOrdersAsync(Guid userId);
    Task<object> GetByIdAsync(Guid orderId, Guid userId, bool isAdmin);
    Task<List<AdminOrderDto>> GetAllAsync(string? status);
    Task<OrderDto> CheckoutAsync(Guid userId, CreateOrderDto dto);
    Task<OrderDto> UpdateStatusAsync(Guid orderId, UpdateOrderStatusDto dto);
    Task<OrderDto> ShipAsync(Guid orderId, ShipOrderDto dto);
    Task DeleteCancelledAsync(Guid orderId);
    Task CancelAsync(Guid orderId, Guid userId);
    Task RequestReturnAsync(Guid orderId, Guid userId);
}

public interface ICourierService
{
    Task<List<CourierDto>> GetAllAsync();
    Task<CourierDto> CreateAsync(SaveCourierDto dto);
    Task<CourierDto> UpdateAsync(Guid id, SaveCourierDto dto);
    Task DeleteAsync(Guid id);
    Task<List<CourierOrderDto>> GetOrdersAsync(Guid courierId);
    Task DeliverAsync(Guid courierId, Guid orderId);
}

public interface IAdminService
{
    Task<AdminStatsDto> GetStatsAsync();
}
