using ECommerce.Application.DTOs;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class AdminService : IAdminService
{
    private readonly IUnitOfWork _uow;

    public AdminService(IUnitOfWork uow) => _uow = uow;

    public async Task<AdminStatsDto> GetStatsAsync()
    {
        var products = await _uow.Products.GetAllAsync();
        var orders = await _uow.Orders.GetAllDetailedAsync();
        var users = await _uow.Users.GetAllAsync();

        var deliveredOrShipped = orders.Where(o =>
            o.Status == OrderStatus.Preparing || o.Status == OrderStatus.Shipped || o.Status == OrderStatus.Delivered);

        return new AdminStatsDto(
            products.Count(p => p.IsActive),
            products.Count(p => p.Stock < 5 && p.IsActive),
            orders.Count,
            orders.Count(o => o.Status == OrderStatus.Preparing),
            users.Count(u => u.Role != "courier"),
            deliveredOrShipped.Sum(o => o.Total),
            products.Where(p => p.Stock < 5 && p.IsActive)
                .OrderBy(p => p.Stock)
                .Select(p => new LowStockProductDto(p.Id, p.Name, p.Stock))
                .ToList());
    }
}
