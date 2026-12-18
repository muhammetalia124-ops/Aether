using ECommerce.Application.DTOs;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class CourierService : ICourierService
{
    private readonly IUnitOfWork _uow;
    private readonly IPasswordHasher _hasher;
    public CourierService(IUnitOfWork uow, IPasswordHasher hasher) { _uow = uow; _hasher = hasher; }

    public async Task<List<CourierDto>> GetAllAsync() => (await _uow.Users.GetAllAsync())
        .Where(u => u.Role == "courier").Select(Map).ToList();

    public async Task<CourierDto> CreateAsync(SaveCourierDto dto)
    {
        Validate(dto, true);
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _uow.Users.GetByEmailAsync(email) != null) throw new ConflictException("Bu e-posta veya kullanici adi zaten kullaniliyor.");
        var user = new User { FullName = dto.FullName.Trim(), Email = email, PasswordHash = _hasher.Hash(dto.Password!), Role = "courier", IsActive = dto.IsActive };
        await _uow.Users.AddAsync(user); await _uow.SaveChangesAsync(); return Map(user);
    }

    public async Task<CourierDto> UpdateAsync(Guid id, SaveCourierDto dto)
    {
        Validate(dto, false);
        var user = await _uow.Users.GetByIdAsync(id);
        if (user == null || user.Role != "courier") throw new NotFoundException("Kurye bulunamadi.");
        var email = dto.Email.Trim().ToLowerInvariant();
        var duplicate = await _uow.Users.GetByEmailAsync(email);
        if (duplicate != null && duplicate.Id != id) throw new ConflictException("Bu e-posta veya kullanici adi zaten kullaniliyor.");
        user.FullName = dto.FullName.Trim(); user.Email = email;
        if (!string.IsNullOrWhiteSpace(dto.Password)) user.PasswordHash = _hasher.Hash(dto.Password);
        if (user.IsActive && !dto.IsActive) await _uow.RefreshTokens.DeleteAllForUserAsync(user.Id);
        user.IsActive = dto.IsActive;
        await _uow.SaveChangesAsync(); return Map(user);
    }

    public async Task DeleteAsync(Guid id)
    {
        var user = await _uow.Users.GetByIdAsync(id);
        if (user == null || user.Role != "courier") throw new NotFoundException("Kurye bulunamadi.");
        if (await _uow.Orders.HasShippedOrdersForCourierAsync(id)) throw new ConflictException("Kuryenin kargoda olan siparisi bulunduğu icin silinemez. Once siparisi baska bir kuryeye atayin.");
        await _uow.Users.DeleteAsync(user); await _uow.SaveChangesAsync();
    }

    public async Task<List<CourierOrderDto>> GetOrdersAsync(Guid courierId)
    {
        var courier = await _uow.Users.GetByIdAsync(courierId);
        if (courier == null || courier.Role != "courier" || !courier.IsActive) throw new ForbiddenException("Kurye hesabi aktif degil.");
        return (await _uow.Orders.GetCourierOrdersAsync(courierId)).Select(o => new CourierOrderDto(
            o.Id, o.Id.ToString("N")[..8].ToUpperInvariant(),
            string.IsNullOrWhiteSpace(o.ShippingName) ? o.User.FullName : o.ShippingName!,
            string.IsNullOrWhiteSpace(o.ShippingPhone) ? (string.IsNullOrWhiteSpace(o.User.Phone) ? "Telefon girilmemis" : o.User.Phone!) : o.ShippingPhone!,
            o.ShippingAddress, o.DeliveryNote, o.TrackingCompany, o.TrackingNumber)).ToList();
    }

    public async Task DeliverAsync(Guid courierId, Guid orderId)
    {
        var courier = await _uow.Users.GetByIdAsync(courierId);
        if (courier == null || courier.Role != "courier" || !courier.IsActive) throw new ForbiddenException("Kurye hesabi aktif degil.");
        var order = await _uow.Orders.GetByIdAsync(orderId) ?? throw new NotFoundException("Siparis bulunamadi.");
        if (order.CourierId != courierId) throw new ForbiddenException("Bu siparis size atanmamis.");
        if (order.Status != OrderStatus.Shipped) throw new ValidationException("Yalnizca kargodaki siparis teslim edilebilir.");
        order.Status = OrderStatus.Delivered; order.DeliveredAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync();
    }

    private static void Validate(SaveCourierDto dto, bool create)
    {
        if (string.IsNullOrWhiteSpace(dto.FullName) || dto.FullName.Trim().Length > 150) throw new ValidationException("Ad soyad zorunludur (en fazla 150 karakter).");
        if (string.IsNullOrWhiteSpace(dto.Email) || dto.Email.Trim().Length > 256) throw new ValidationException("E-posta veya kullanici adi zorunludur.");
        if (create && (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)) throw new ValidationException("Sifre en az 6 karakter olmalidir.");
        if (!string.IsNullOrEmpty(dto.Password) && dto.Password.Length < 6) throw new ValidationException("Sifre en az 6 karakter olmalidir.");
    }
    private static CourierDto Map(User u) => new(u.Id, u.FullName, u.Email, u.IsActive);
}
