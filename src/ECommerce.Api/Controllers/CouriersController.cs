using ECommerce.Api.Extensions;
using ECommerce.Application.DTOs;
using ECommerce.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/couriers")]
[Authorize(Policy = "AdminOnly")]
public class CouriersController : ControllerBase
{
    private readonly ICourierService _service;
    public CouriersController(ICourierService service) => _service = service;
    [HttpGet("admin/all")] public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());
    [HttpPost] public async Task<IActionResult> Create([FromBody] SaveCourierDto dto) => Ok(await _service.CreateAsync(dto));
    [HttpPut("{id:guid}")] public async Task<IActionResult> Update(Guid id, [FromBody] SaveCourierDto dto) => Ok(await _service.UpdateAsync(id, dto));
    [HttpDelete("{id:guid}")] public async Task<IActionResult> Delete(Guid id) { await _service.DeleteAsync(id); return Ok(new { message = "Kurye silindi." }); }
}
