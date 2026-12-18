using ECommerce.Api.Configuration;
using Microsoft.AspNetCore.RateLimiting;
using ECommerce.Api.Extensions;
using ECommerce.Api.Extensions;
using ECommerce.Application.DTOs;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService) => _orderService = orderService;

    [HttpGet("my")]
    [Authorize(Policy = "NotCourier")]
    public async Task<IActionResult> GetMyOrders() =>
        Ok(await _orderService.GetMyOrdersAsync(User.UserId()));

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "NotCourier")]
    public async Task<IActionResult> GetById(Guid id) =>
        Ok(await _orderService.GetByIdAsync(id, User.UserId(), User.IsAdmin()));

    [HttpPost("checkout")]
    [Authorize(Policy = "NotCourier")]
    [EnableRateLimiting(RateLimitPolicies.UserWrite)]
    public async Task<IActionResult> Checkout([FromBody] CreateOrderDto dto) =>
        Ok(await _orderService.CheckoutAsync(User.UserId(), dto));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Policy = "NotCourier")]
    [EnableRateLimiting(RateLimitPolicies.UserWrite)]
    public async Task<IActionResult> Cancel(Guid id)
    {
        await _orderService.CancelAsync(id, User.UserId());
        return Ok(new { message = "Siparisiniz iptal edildi ve stoklar geri alindi." });
    }

    [HttpPost("{id:guid}/return-request")]
    [Authorize(Policy = "NotCourier")]
    [EnableRateLimiting(RateLimitPolicies.UserWrite)]
    public async Task<IActionResult> RequestReturn(Guid id)
    {
        await _orderService.RequestReturnAsync(id, User.UserId());
        return Ok(new { message = "Iade talebiniz alindi." });
    }

    [HttpGet("admin/all")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> GetAll([FromQuery] string? status) =>
        Ok(await _orderService.GetAllAsync(status));

    [HttpPatch("admin/{id:guid}/ship")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Ship(Guid id, [FromBody] ShipOrderDto dto) =>
        Ok(await _orderService.ShipAsync(id, dto));

    [HttpDelete("admin/{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> DeleteHistory(Guid id)
    {
        await _orderService.DeleteHistoryAsync(id);
        return Ok(new { message = "Sipariş geçmişinden kayıt silindi." });
    }

    [HttpPatch("admin/{id:guid}/status")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateOrderStatusDto dto) =>
        Ok(await _orderService.UpdateStatusAsync(id, dto));
}
