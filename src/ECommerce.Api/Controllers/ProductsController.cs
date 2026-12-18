using ECommerce.Application.DTOs;
using ECommerce.Application.Interfaces;
using ECommerce.Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService) => _productService = productService;

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> GetList([FromQuery] ProductQueryDto query) =>
        Ok(await _productService.GetListAsync(query));

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetById(Guid id) =>
        Ok(await _productService.GetByIdAsync(id));

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Create([FromBody] CreateProductDto dto) =>
        Ok(await _productService.CreateAsync(dto));

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductDto dto) =>
        Ok(await _productService.UpdateAsync(id, dto));

    [HttpPatch("{id:guid}/quick-update")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> QuickUpdate(Guid id, [FromBody] QuickUpdateProductDto dto)
    {
        await _productService.QuickUpdateAsync(id, dto);
        return Ok(new { message = "Fiyat ve stok guncellendi." });
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _productService.DeleteAsync(id);
        return Ok(new { message = "Urun silindi." });
    }
}
