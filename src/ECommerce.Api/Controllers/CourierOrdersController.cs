using ECommerce.Api.Extensions;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ECommerce.Infrastructure.Persistence;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/courier/orders")]
[Authorize(Policy = "CourierOnly")]
public class CourierOrdersController : ControllerBase
{
    private readonly ICourierService _service;
    private readonly ECommerceDbContext _db;
    public CourierOrdersController(ICourierService service, ECommerceDbContext db) { _service = service; _db = db; }
    private async Task EnsureActive()
    {
        if (!await _db.Users.AnyAsync(u => u.Id == User.UserId() && u.Role == "courier" && u.IsActive))
            throw new ECommerce.Application.Exceptions.ForbiddenException("Kurye hesabi aktif degil.");
    }
    [HttpGet] public async Task<IActionResult> Get() { await EnsureActive(); return Ok(await _service.GetOrdersAsync(User.UserId())); }
    [HttpPatch("{id:guid}/deliver")] public async Task<IActionResult> Deliver(Guid id) { await EnsureActive(); await _service.DeliverAsync(User.UserId(), id); return Ok(new { message = "Siparis teslim edildi." }); }
}
