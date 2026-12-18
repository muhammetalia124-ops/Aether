using ECommerce.Application.DTOs;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ECommerce.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly ECommerceDbContext _context;
    private readonly IPaymentService _payment;

    public UnitOfWork(
        ECommerceDbContext context,
        IUserRepository users,
        ICategoryRepository categories,
        IProductRepository products,
        IOrderRepository orders,
        IReviewRepository reviews,
        ICouponRepository coupons,
        IBannerRepository banners,
        IRefreshTokenRepository refreshTokens,
        IPaymentService payment)
    {
        _context = context;
        _payment = payment;
        Users = users;
        Categories = categories;
        Products = products;
        Orders = orders;
        Reviews = reviews;
        Coupons = coupons;
        Banners = banners;
        RefreshTokens = refreshTokens;
    }

    public IUserRepository Users { get; }
    public ICategoryRepository Categories { get; }
    public IProductRepository Products { get; }
    public IOrderRepository Orders { get; }
    public IReviewRepository Reviews { get; }
    public ICouponRepository Coupons { get; }
    public IBannerRepository Banners { get; }
    public IRefreshTokenRepository RefreshTokens { get; }

    public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();

    public async Task<(Order Order, decimal SubTotal, decimal Discount, decimal Total)> CheckoutAsync(
        Guid userId, CreateOrderDto dto, string address, string shippingName, string shippingPhone)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var productIds = dto.Items.Select(i => i.ProductId).ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.Id) && p.IsActive)
                .ToListAsync();

            if (products.Count != productIds.Distinct().Count())
                throw new ValidationException("Sepetinizdeki bazI urunler artik satista degil.");

            var productMap = products.ToDictionary(p => p.Id);
            var items = new List<OrderItem>();
            decimal subTotal = 0m;

            foreach (var line in dto.Items)
            {
                var product = productMap[line.ProductId];
                var stockRows = await _context.Database.ExecuteSqlRawAsync(
                    "UPDATE products SET stock = stock - {0} WHERE id = {1} AND stock >= {0}",
                    line.Quantity, line.ProductId);
                if (stockRows == 0)
                    throw new ValidationException(
                        $"\"{product.Name}\" icin yeterli stok yok (kalan: {product.Stock}).");

                var lineTotal = product.Price * line.Quantity;
                subTotal += lineTotal;
                items.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ImageUrl = null,
                    UnitPrice = product.Price,
                    Quantity = line.Quantity,
                    LineTotal = lineTotal
                });
            }

            string? couponCode = null;
            decimal discount = 0m;
            Coupon? coupon = null;
            if (!string.IsNullOrWhiteSpace(dto.CouponCode))
            {
                coupon = await _context.Coupons.Include(c => c.Category)
                    .FirstOrDefaultAsync(c => c.Code == dto.CouponCode.Trim().ToUpperInvariant());
                var preview = Application.Services.CouponService.ValidateForItems(coupon, products,
                    dto.Items.Select(i => new CouponItemRequestDto(i.ProductId, i.Quantity)).ToList(),
                    subTotal, dto.CouponCode, coupon?.Category?.Name);
                if (!preview.Valid)
                    throw new ValidationException(preview.Message);
                discount = preview.Discount;
                couponCode = coupon!.Code;
            }

            var payment = await _payment.ChargeAsync(subTotal - discount, "TRY", userId);
            if (!payment.Success) throw new ValidationException(payment.Message);

            var order = new Order
            {
                UserId = userId,
                Status = OrderStatus.Preparing,
                SubTotal = subTotal,
                Discount = discount,
                Total = subTotal - discount,
                CouponCode = couponCode,
                PaymentProvider = _payment.Provider,
                PaymentReference = payment.Reference,
                ShippingAddress = address,
                ShippingName = shippingName,
                ShippingPhone = shippingPhone,
                Items = items
            };
            await _context.Orders.AddAsync(order);

            await _context.SaveChangesAsync();
            await _context.Entry(order).Reference(o => o.User).LoadAsync();
            await transaction.CommitAsync();
            return (order, subTotal, discount, order.Total);
        }
        catch (PostgresException ex) when (ex.SqlState == "40001")
        {
            await transaction.RollbackAsync();
            throw new ValidationException("Urun stok su anda baska bir islem tarafindan rezerve edildi. Lutfen tekrar deneyin.");
        }
    }

    public async Task CancelAndRestockAsync(Order order)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            foreach (var item in order.Items)
            {
                await _context.Database.ExecuteSqlRawAsync(
                    "UPDATE products SET stock = stock + {0} WHERE id = {1}",
                    item.Quantity, item.ProductId);
            }
            order.Status = OrderStatus.Cancelled;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (PostgresException ex) when (ex.SqlState == "40001")
        {
            await transaction.RollbackAsync();
            throw new ValidationException("Stok guncellemesi su anda baska bir islem tarafindan engellendi. Lutfen tekrar deneyin.");
        }
    }
}
