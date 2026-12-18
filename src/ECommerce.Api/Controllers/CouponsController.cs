using ECommerce.Api.Configuration;
using Microsoft.AspNetCore.RateLimiting;
using ECommerce.Api.Extensions;
using ECommerce.Application.DTOs;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CouponsController : ControllerBase
{
    private readonly ICouponService _couponService;

    public CouponsController(ICouponService couponService) => _couponService = couponService;

    [HttpPost("validate")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Coupon)]
    public async Task<IActionResult> Validate([FromBody] ValidateCouponRequest request) =>
        Ok(await _couponService.ValidateAsync(request.Code, request.CartTotal, request.Items));

    [HttpGet("admin/all")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> GetAll() => Ok(await _couponService.GetAllAsync());

    [HttpPost("admin")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create([FromBody] SaveCouponDto dto) =>
        Ok(await _couponService.CreateAsync(dto));

    [HttpPut("admin/{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveCouponDto dto)
    {
        await _couponService.UpdateAsync(id, dto);
        return Ok(new { message = "Kupon guncellendi." });
    }

    [HttpDelete("admin/{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _couponService.DeleteAsync(id);
        return Ok(new { message = "Kupon silindi." });
    }

    public record ValidateCouponRequest(string? Code, decimal CartTotal, List<CouponItemRequestDto>? Items = null);
}
