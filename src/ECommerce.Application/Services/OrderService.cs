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

    public async Task<object> GetByIdAsync(Guid orderId, Guid userId, bool isAdmin)
    {
        var order = await _uow.Orders.GetDetailAsync(orderId)
            ?? throw new NotFoundException("Siparis bulunamadi.");
        if (!isAdmin && order.UserId != userId)
            throw new ForbiddenException("Bu siparisi goruntuleme yetkiniz yok.");
        return isAdmin ? MapAdmin(order) : Map(order);
    }

    public async Task<List<AdminOrderDto>> GetAllAsync(string? status)
    {
        var orders = await _uow.Orders.GetAllDetailedAsync();
        if (!string.IsNullOrWhiteSpace(status) && OrderStatus.All.Contains(status))
            orders = orders.Where(o => o.Status == status).ToList();
        return orders.Select(MapAdmin).ToList();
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
        var name = string.IsNullOrWhiteSpace(dto.ShippingName) ? user.FullName : dto.ShippingName.Trim();
        var phone = string.IsNullOrWhiteSpace(dto.ShippingPhone) ? user.Phone : dto.ShippingPhone;
        if (string.IsNullOrWhiteSpace(name)) throw new ValidationException("Alıcı adı zorunludur.");
        if (name.Trim().Length > 150) throw new ValidationException("Alıcı adı en fazla 150 karakter olabilir.");
        if (string.IsNullOrWhiteSpace(address)) throw new ValidationException("Teslimat adresi zorunludur.");
        if (address.Trim().Length > 1000) throw new ValidationException("Teslimat adresi en fazla 1000 karakter olabilir.");
        if (string.IsNullOrWhiteSpace(phone)) throw new ValidationException("Telefon numarası zorunludur.");
        var cleanedPhone = System.Text.RegularExpressions.Regex.Replace(phone, "[\\s()-]", "");
        if (!System.Text.RegularExpressions.Regex.IsMatch(cleanedPhone, @"^\+?[0-9]{10,15}$"))
            throw new ValidationException("Geçerli bir telefon numarası girin.");
        var result = await _uow.CheckoutAsync(userId, dto, address!, name, cleanedPhone);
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

        if (dto.Status == OrderStatus.Shipped)
            throw new ValidationException("Kargo bilgilerini Kargoya Ver penceresinden kaydedin.");
        order.Status = dto.Status;
        if (dto.Status == OrderStatus.Delivered) order.DeliveredAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync();
        return Map(order);
    }

    public async Task<OrderDto> ShipAsync(Guid orderId, ShipOrderDto dto)
    {
        var order = await _uow.Orders.GetDetailAsync(orderId) ?? throw new NotFoundException("Siparis bulunamadi.");
        if (order.Status is not (OrderStatus.Preparing or OrderStatus.Shipped))
            throw new ValidationException("Yalnizca hazirlanan veya kargodaki siparisler guncellenebilir.");
        if (dto.CourierId.HasValue)
        {
            var courier = await _uow.Users.GetByIdAsync(dto.CourierId.Value);
            if (courier == null || courier.Role != "courier" || !courier.IsActive)
                throw new ValidationException("Secilen kurye bulunamadi veya aktif degil.");
        }
        if (!dto.CourierId.HasValue && string.IsNullOrWhiteSpace(dto.TrackingCompany) && string.IsNullOrWhiteSpace(dto.TrackingNumber) && string.IsNullOrWhiteSpace(dto.DeliveryNote))
            throw new ValidationException("Kurye secin veya kargo firmasi, takip numarasi ya da teslimat notundan en az birini girin.");
        if (!string.IsNullOrWhiteSpace(dto.TrackingCompany) && dto.TrackingCompany.Trim().Length > 100) throw new ValidationException("Kargo firması en fazla 100 karakter olabilir.");
        if (!string.IsNullOrWhiteSpace(dto.TrackingNumber) && dto.TrackingNumber.Trim().Length > 100) throw new ValidationException("Takip numarası en fazla 100 karakter olabilir.");
        if (!string.IsNullOrWhiteSpace(dto.DeliveryNote) && dto.DeliveryNote.Trim().Length > 1000) throw new ValidationException("Teslimat notu en fazla 1000 karakter olabilir.");
        order.Status = OrderStatus.Shipped;
        order.ShippedAt ??= DateTime.UtcNow;
        order.CourierId = dto.CourierId;
        order.TrackingCompany = string.IsNullOrWhiteSpace(dto.TrackingCompany) ? null : dto.TrackingCompany.Trim();
        order.TrackingNumber = string.IsNullOrWhiteSpace(dto.TrackingNumber) ? null : dto.TrackingNumber.Trim();
        order.DeliveryNote = string.IsNullOrWhiteSpace(dto.DeliveryNote) ? null : dto.DeliveryNote.Trim();
        await _uow.SaveChangesAsync();
        return Map(order);
    }

    public async Task DeleteHistoryAsync(Guid orderId)
    {
        var order = await _uow.Orders.GetDetailAsync(orderId)
            ?? throw new NotFoundException("Sipariş bulunamadı.");
        if (order.Status != OrderStatus.Cancelled && order.Status != OrderStatus.Delivered)
            throw new ValidationException("Yalnızca teslim edilmiş veya iptal edilmiş siparişler silinebilir.");

        await _uow.Orders.DeleteAsync(order);
        await _uow.SaveChangesAsync();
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

    internal static AdminOrderDto MapAdmin(Order o) => new(
        o.Id, o.Status, o.SubTotal, o.Discount, o.Total, o.CouponCode, o.ShippingAddress,
        o.ShippingName ?? o.User.FullName, o.ShippingPhone ?? o.User.Phone, o.TrackingCompany, o.TrackingNumber,
        o.Courier?.FullName, o.DeliveryNote, o.ShippedAt, o.DeliveredAt, o.CreatedAt,
        o.Items.Select(i => new OrderItemDto(i.Id, i.ProductId, i.ProductName, i.ImageUrl ?? i.Product?.Images?.FirstOrDefault()?.Url,
            i.UnitPrice, i.Quantity, i.LineTotal)).ToList(), o.User.Email, o.User.FullName, o.PaymentProvider, o.PaymentReference);

    internal static OrderDto Map(Order o) => new(
        o.Id, o.Status, o.SubTotal, o.Discount, o.Total, o.CouponCode, o.ShippingAddress,
        o.TrackingCompany, o.TrackingNumber, o.CreatedAt,
        o.Items.Select(i => new OrderItemDto(i.Id, i.ProductId, i.ProductName, i.ImageUrl ?? i.Product?.Images?.FirstOrDefault()?.Url,
            i.UnitPrice, i.Quantity, i.LineTotal)).ToList(),
        o.User.Email, o.User.FullName, o.PaymentProvider, o.PaymentReference, o.ShippingName ?? o.User.FullName, o.ShippingPhone ?? o.User.Phone);
}
