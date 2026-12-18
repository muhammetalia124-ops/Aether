using ECommerce.Application.DTOs;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BannersController : ControllerBase
{
    private readonly IBannerService _bannerService;

    public BannersController(IBannerService bannerService) => _bannerService = bannerService;

    [HttpGet("active")]
    [AllowAnonymous]
    public async Task<IActionResult> GetActive() => Ok(await _bannerService.GetActiveAsync());

    [HttpGet("admin/all")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> GetAll() => Ok(await _bannerService.GetAllAsync());

    [HttpPost("admin")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create([FromBody] SaveBannerDto dto) =>
        Ok(await _bannerService.CreateAsync(dto));

    [HttpPut("admin/{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SaveBannerDto dto)
    {
        await _bannerService.UpdateAsync(id, dto);
        return Ok(new { message = "Banner guncellendi." });
    }

    [HttpDelete("admin/{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _bannerService.DeleteAsync(id);
        return Ok(new { message = "Banner silindi." });
    }
}
