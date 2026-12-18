using ECommerce.Application.DTOs;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class OrderService : IOrderService
{
    private readonly IUnitOfWork _uow;
    public OrderService(IUnitOfWork uow) => _uow = uow;

    public async Task<List<OrderDto>> GetMyOrdersAsync(Guid userId)
    {
        var orders = await _uow.Orders.GetByUserAsync(userId);
        return orders.Select(Map).ToList();
    }

    public async Task<OrderDto> GetByIdAsync(Guid orderId, Guid userId, bool isAdmin)
    {
        var order = await _uow.Orders.GetDetailAsync(orderId)
            ?? throw new NotFoundException("Siparis bulunamadi.");
        if (!isAdmin && order.UserId != userId)
            throw new ForbiddenException("Bu siparisi goruntuleme yetkiniz yok.");
        return Map(order);
    }

    public async Task<List<OrderDto>> GetAllAsync(string? status)
    {
        var orders = await _uow.Orders.GetAllDetailedAsync();
        if (!string.IsNullOrWhiteSpace(status) && OrderStatus.All.Contains(status))
            orders = orders.Where(o => o.Status == status).ToList();
        return orders.Select(Map).ToList();
    }

    public async Task<OrderDto> CheckoutAsync(Guid userId, CreateOrderDto dto)
    {
        if (dto.Items == null || dto.Items.Count == 0)
            throw new ValidationException("Sepetiniz bos.");
        if (dto.Items.Any(i => i.Quantity < 1))
            throw new ValidationException("Urun adedi en az 1 olmalidir.");
        if (dto.Items.Any(i => dto.Items.Count(x => x.ProductId == i.ProductId) > 1))
            throw new ValidationException("Sepette ayni urunden birden fazla satir var.");

        var user = await _uow.Users.GetByIdAsync(userId)
            ?? throw new NotFoundException("Kullanici bulunamadi.");
        var address = string.IsNullOrWhiteSpace(dto.ShippingAddress) ? user.Address : dto.ShippingAddress;
        if (string.IsNullOrWhiteSpace(address))
            throw new ValidationException("Teslimat adresi girilmemis. Profilinizden adres ekleyin.");

        var result = await _uow.CheckoutAsync(userId, dto, address);
        return Map(result.Order);
    }

    public async Task<OrderDto> UpdateStatusAsync(Guid orderId, UpdateOrderStatusDto dto)
    {
        if (!OrderStatus.All.Contains(dto.Status))
            throw new ValidationException("Gecersiz siparis durumu.");
        var order = await _uow.Orders.GetDetailAsync(orderId)
            ?? throw new NotFoundException("Siparis bulunamadi.");
        if (order.Status == OrderStatus.Cancelled || order.Status == OrderStatus.ReturnRequested)
            throw new ValidationException("Iptal edilen veya iade talebi olan siparisin durumu degistirilemez.");

        order.Status = dto.Status;
        if (dto.Status == OrderStatus.Shipped)
        {
            if (string.IsNullOrWhiteSpace(dto.TrackingCompany) || string.IsNullOrWhiteSpace(dto.TrackingNumber))
                throw new ValidationException("Kargoya verirken kargo firmasi ve takip kodu girilmelidir.");
            order.TrackingCompany = dto.TrackingCompany.Trim();
            order.TrackingNumber = dto.TrackingNumber.Trim();
        }
        await _uow.SaveChangesAsync();
        return Map(order);
    }

    public async Task CancelAsync(Guid orderId, Guid userId)
    {
        var order = await _uow.Orders.GetDetailAsync(orderId)
            ?? throw new NotFoundException("Siparis bulunamadi.");
        if (order.UserId != userId)
            throw new ForbiddenException("Bu siparisi iptal etme yetkiniz yok.");
        if (order.Status != OrderStatus.Preparing)
            throw new ValidationException("Sadece hazirlaniyor asamasindaki siparisler iptal edilebilir.");
        await _uow.CancelAndRestockAsync(order);
    }

    public async Task RequestReturnAsync(Guid orderId, Guid userId)
    {
        var order = await _uow.Orders.GetDetailAsync(orderId)
            ?? throw new NotFoundException("Siparis bulunamadi.");
        if (order.UserId != userId)
            throw new ForbiddenException("Bu siparis icin iade talebi acma yetkiniz yok.");
        if (order.Status != OrderStatus.Shipped)
            throw new ValidationException("Iade talebi sadece kargodaki siparisler icin acilabilir.");
        order.Status = OrderStatus.ReturnRequested;
        await _uow.SaveChangesAsync();
    }

    internal static OrderDto Map(Order o) => new(
        o.Id, o.Status, o.SubTotal, o.Discount, o.Total, o.CouponCode, o.ShippingAddress,
        o.TrackingCompany, o.TrackingNumber, o.CreatedAt,
        o.Items.Select(i => new OrderItemDto(i.Id, i.ProductId, i.ProductName, i.ImageUrl ?? i.Product?.Images?.FirstOrDefault()?.Url,
            i.UnitPrice, i.Quantity, i.LineTotal)).ToList(),
        o.User.Email, o.User.FullName, o.PaymentProvider, o.PaymentReference);
}
