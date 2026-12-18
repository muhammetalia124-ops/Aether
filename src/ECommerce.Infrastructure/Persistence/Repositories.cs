using ECommerce.Application.DTOs;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ECommerceDbContext _context;
    public UserRepository(ECommerceDbContext context) => _context = context;

    public Task<User?> GetByIdAsync(Guid id) => _context.Users.FirstOrDefaultAsync(u => u.Id == id);
    public Task<User?> GetByEmailAsync(string email) => _context.Users.FirstOrDefaultAsync(u => u.Email == email);
    public Task<List<User>> GetAllAsync() => _context.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();
    public Task AddAsync(User user) => _context.Users.AddAsync(user).AsTask();
    public Task DeleteAsync(User user) { _context.Users.Remove(user); return Task.CompletedTask; }
}

public class CategoryRepository : ICategoryRepository
{
    private readonly ECommerceDbContext _context;
    public CategoryRepository(ECommerceDbContext context) => _context = context;

    public Task<Category?> GetByIdAsync(Guid id) => _context.Categories.FirstOrDefaultAsync(c => c.Id == id);

    public Task<Category?> GetByIdWithProductsAsync(Guid id) =>
        _context.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id);

    public Task<List<Category>> GetAllWithCountsAsync() =>
        _context.Categories.OrderBy(c => c.Name).Include(c => c.Products).ToListAsync();

    public Task AddAsync(Category category) => _context.Categories.AddAsync(category).AsTask();
    public Task DeleteAsync(Category category)
    {
        _context.Categories.Remove(category);
        return Task.CompletedTask;
    }
}

public class ProductRepository : IProductRepository
{
    private readonly ECommerceDbContext _context;
    public ProductRepository(ECommerceDbContext context) => _context = context;

    public Task<Product?> GetByIdAsync(Guid id) => _context.Products.FirstOrDefaultAsync(p => p.Id == id);

    public Task<Product?> GetByIdWithImagesAsync(Guid id) =>
        _context.Products.Include(p => p.Images).Include(p => p.OrderItems).FirstOrDefaultAsync(p => p.Id == id);

    public Task<Product?> GetDetailAsync(Guid id) =>
        _context.Products
            .Include(p => p.Category)
            .Include(p => p.Images)
            .Include(p => p.Reviews).ThenInclude(r => r.User)
            .FirstOrDefaultAsync(p => p.Id == id);

    public Task<List<Product>> GetAllAsync() =>
        _context.Products.Include(p => p.Category).Include(p => p.Images).ToListAsync();

    public Task<List<Product>> GetByIdsAsync(List<Guid> ids) => _context.Products.Where(p => ids.Contains(p.Id) && p.IsActive).ToListAsync();

    public async Task<(List<Product> Items, int Total)> GetPagedAsync(ProductQueryDto q)
    {
        var query = _context.Products
            .Include(p => p.Category)
            .Include(p => p.Images.Where(i => i.IsCover).OrderBy(i => i.SortOrder).Take(1))
            .Include(p => p.Reviews)
            .AsNoTracking()
            .AsQueryable();

        if (!q.Featured)
            query = query.Where(p => p.IsActive);
        if (q.CategoryId.HasValue)
            query = query.Where(p => p.CategoryId == q.CategoryId);
        if (q.MinPrice.HasValue)
            query = query.Where(p => p.Price >= q.MinPrice.Value);
        if (q.MaxPrice.HasValue)
            query = query.Where(p => p.Price <= q.MaxPrice.Value);
        if (q.InStockOnly == true)
            query = query.Where(p => p.Stock > 0);
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Description.ToLower().Contains(term));
        }

        query = q.Sort switch
        {
            "price-asc" => query.OrderBy(p => p.Price),
            "price-desc" => query.OrderByDescending(p => p.Price),
            "newest" => query.OrderByDescending(p => p.CreatedAt),
            _ => query.OrderByDescending(p => p.IsFeatured).ThenByDescending(p => p.CreatedAt)
        };

        var total = await query.CountAsync();
        var items = await query
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .ToListAsync();
        return (items, total);
    }

    public Task AddAsync(Product product) => _context.Products.AddAsync(product).AsTask();
    public Task DeleteAsync(Product product)
    {
        _context.Products.Remove(product);
        return Task.CompletedTask;
    }
}

public class OrderRepository : IOrderRepository
{
    private readonly ECommerceDbContext _context;
    public OrderRepository(ECommerceDbContext context) => _context = context;

    public Task<Order?> GetByIdAsync(Guid id) => _context.Orders.FirstOrDefaultAsync(o => o.Id == id);

    public Task<Order?> GetDetailAsync(Guid id) =>
        _context.Orders
            .Include(o => o.User)
            .Include(o => o.Courier)
            .Include(o => o.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Images.Where(img => img.IsCover).OrderBy(img => img.SortOrder).Take(1))
            .FirstOrDefaultAsync(o => o.Id == id);

    public Task<List<Order>> GetByUserAsync(Guid userId) =>
        _context.Orders
            .Include(o => o.User)
            .Include(o => o.Courier)
            .Include(o => o.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Images.Where(img => img.IsCover).OrderBy(img => img.SortOrder).Take(1))
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

    public Task<List<Order>> GetAllDetailedAsync() =>
        _context.Orders
            .Include(o => o.User)
            .Include(o => o.Courier)
            .Include(o => o.Items).ThenInclude(i => i.Product).ThenInclude(p => p.Images.Where(img => img.IsCover).OrderBy(img => img.SortOrder).Take(1))
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

    public Task<bool> HasDeliveredOrderForProductAsync(Guid userId, Guid productId) =>
        _context.OrderItems
            .AnyAsync(i => i.ProductId == productId
                && i.Order.UserId == userId
                && i.Order.Status == OrderStatus.Delivered);

    public Task<List<Order>> GetCourierOrdersAsync(Guid courierId) => _context.Orders.Include(o => o.User)
        .Where(o => o.CourierId == courierId && o.Status == OrderStatus.Shipped).OrderBy(o => o.CreatedAt).ToListAsync();
    public Task<bool> HasShippedOrdersForCourierAsync(Guid courierId) => _context.Orders.AnyAsync(o => o.CourierId == courierId && o.Status == OrderStatus.Shipped);
    public Task AddAsync(Order order) => _context.Orders.AddAsync(order).AsTask();
    public Task DeleteAsync(Order order) { _context.Orders.Remove(order); return Task.CompletedTask; }
}

public class ReviewRepository : IReviewRepository
{
    private readonly ECommerceDbContext _context;
    public ReviewRepository(ECommerceDbContext context) => _context = context;

    public Task<Review?> GetUserReviewAsync(Guid userId, Guid productId) =>
        _context.Reviews.FirstOrDefaultAsync(r => r.UserId == userId && r.ProductId == productId);

    public Task AddAsync(Review review) => _context.Reviews.AddAsync(review).AsTask();
    public Task<Review?> GetByIdAsync(Guid id) => _context.Reviews.FirstOrDefaultAsync(r => r.Id == id);
    public Task DeleteAsync(Review review) { _context.Reviews.Remove(review); return Task.CompletedTask; }
}

public class CouponRepository : ICouponRepository
{
    private readonly ECommerceDbContext _context;
    public CouponRepository(ECommerceDbContext context) => _context = context;

    public Task<Coupon?> GetByIdAsync(Guid id) => _context.Coupons.FirstOrDefaultAsync(c => c.Id == id);
    public Task<Coupon?> GetByCodeAsync(string code) => _context.Coupons.Include(c => c.Category).FirstOrDefaultAsync(c => c.Code == code);
    public Task<List<Coupon>> GetAllAsync() => _context.Coupons.Include(c => c.Category).ToListAsync();
    public Task AddAsync(Coupon coupon) => _context.Coupons.AddAsync(coupon).AsTask();
    public Task DeleteAsync(Coupon coupon)
    {
        _context.Coupons.Remove(coupon);
        return Task.CompletedTask;
    }
}

public class BannerRepository : IBannerRepository
{
    private readonly ECommerceDbContext _context;
    public BannerRepository(ECommerceDbContext context) => _context = context;

    public Task<Banner?> GetByIdAsync(Guid id) => _context.Banners.FirstOrDefaultAsync(b => b.Id == id);
    public Task<List<Banner>> GetAllAsync() => _context.Banners.ToListAsync();

    public Task<List<Banner>> FindAsync(System.Linq.Expressions.Expression<Func<Banner, bool>> predicate) =>
        _context.Banners.Where(predicate).ToListAsync();

    public Task AddAsync(Banner banner) => _context.Banners.AddAsync(banner).AsTask();
    public Task DeleteAsync(Banner banner)
    {
        _context.Banners.Remove(banner);
        return Task.CompletedTask;
    }
}

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly ECommerceDbContext _context;
    public RefreshTokenRepository(ECommerceDbContext context) => _context = context;

    public async Task<RefreshToken?> ConsumeAsync(string token)
    {
        var entity = await _context.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Token == token && !t.Revoked && t.ExpiresAt > DateTime.UtcNow);
        if (entity == null) return null;

        // Atomik silme: ayni token ayni anda iki kez gelirse yalnizca biri basarili olur.
        var deleted = await _context.RefreshTokens.Where(t => t.Id == entity.Id).ExecuteDeleteAsync();
        return deleted == 1 ? entity : null;
    }

    public Task AddAsync(RefreshToken token) => _context.RefreshTokens.AddAsync(token).AsTask();

    public Task DeleteAsync(string token) =>
        _context.RefreshTokens.Where(t => t.Token == token).ExecuteDeleteAsync();

    public Task DeleteAllForUserAsync(Guid userId) => _context.RefreshTokens.Where(t => t.UserId == userId).ExecuteDeleteAsync();

    public Task DeleteStaleAsync(Guid userId) =>
        _context.RefreshTokens
            .Where(t => t.UserId == userId && (t.Revoked || t.ExpiresAt <= DateTime.UtcNow))
            .ExecuteDeleteAsync();
}
