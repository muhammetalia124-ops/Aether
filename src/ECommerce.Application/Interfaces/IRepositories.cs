using ECommerce.Application.DTOs;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id);
    Task<User?> GetByEmailAsync(string email);
    Task<List<User>> GetAllAsync();
    Task AddAsync(User user);
    Task DeleteAsync(User user);
}

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(Guid id);
    Task<Category?> GetByIdWithProductsAsync(Guid id);
    Task<List<Category>> GetAllWithCountsAsync();
    Task AddAsync(Category category);
    Task DeleteAsync(Category category);
}

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(Guid id);
    Task<Product?> GetByIdWithImagesAsync(Guid id);
    Task<Product?> GetDetailAsync(Guid id);
    Task<List<Product>> GetAllAsync();
    Task<List<Product>> GetByIdsAsync(List<Guid> ids);
    Task<(List<Product> Items, int Total)> GetPagedAsync(ProductQueryDto query);
    Task AddAsync(Product product);
    Task DeleteAsync(Product product);
}

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id);
    Task<Order?> GetDetailAsync(Guid id);
    Task<List<Order>> GetByUserAsync(Guid userId);
    Task<List<Order>> GetAllDetailedAsync();
    Task<List<Order>> GetCourierOrdersAsync(Guid courierId);
    Task<bool> HasShippedOrdersForCourierAsync(Guid courierId);
    Task<bool> HasDeliveredOrderForProductAsync(Guid userId, Guid productId);
    Task AddAsync(Order order);
    Task DeleteAsync(Order order);
}

public interface IReviewRepository
{
    Task<Review?> GetUserReviewAsync(Guid userId, Guid productId);
    Task AddAsync(Review review);
    Task<Review?> GetByIdAsync(Guid id);
    Task DeleteAsync(Review review);
}

public interface ICouponRepository
{
    Task<Coupon?> GetByIdAsync(Guid id);
    Task<Coupon?> GetByCodeAsync(string code);
    Task<List<Coupon>> GetAllAsync();
    Task AddAsync(Coupon coupon);
    Task DeleteAsync(Coupon coupon);
}

public interface IBannerRepository
{
    Task<Banner?> GetByIdAsync(Guid id);
    Task<List<Banner>> GetAllAsync();
    Task<List<Banner>> FindAsync(System.Linq.Expressions.Expression<Func<Banner, bool>> predicate);
    Task AddAsync(Banner banner);
    Task DeleteAsync(Banner banner);
}

public interface IRefreshTokenRepository
{
    /// <summary>Gecerli token'i atomik olarak siler ve dondurur. Gecersiz veya zaten kullanilmissa null.</summary>
    Task<RefreshToken?> ConsumeAsync(string token);
    Task AddAsync(RefreshToken token);
    Task DeleteAsync(string token);
    /// <summary>Kullanicinin suresi dolmus veya iptal edilmis token'larini siler.</summary>
    Task DeleteStaleAsync(Guid userId);
    Task DeleteAllForUserAsync(Guid userId);
}

public interface IUnitOfWork
{
    IUserRepository Users { get; }
    ICategoryRepository Categories { get; }
    IProductRepository Products { get; }
    IOrderRepository Orders { get; }
    IReviewRepository Reviews { get; }
    ICouponRepository Coupons { get; }
    IBannerRepository Banners { get; }
    IRefreshTokenRepository RefreshTokens { get; }

    Task<int> SaveChangesAsync();
    Task<(Order Order, decimal SubTotal, decimal Discount, decimal Total)> CheckoutAsync(
        Guid userId, CreateOrderDto dto, string address, string shippingName, string shippingPhone);
    Task CancelAndRestockAsync(Order order);
}
