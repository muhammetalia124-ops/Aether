using ECommerce.Application.DTOs;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _uow;

    public CategoryService(IUnitOfWork uow) => _uow = uow;

    public async Task<List<CategoryDto>> GetAllAsync()
    {
        var categories = await _uow.Categories.GetAllWithCountsAsync();
        return categories
            .Select(c => new CategoryDto(c.Id, c.Name, c.Products.Count, c.ImageUrl))
            .ToList();
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new ValidationException("Kategori adi zorunludur.");
        var category = new Category { Name = dto.Name.Trim(), ImageUrl = dto.ImageUrl };
        await _uow.Categories.AddAsync(category);
        await _uow.SaveChangesAsync();
        return new CategoryDto(category.Id, category.Name, 0, category.ImageUrl);
    }

    public async Task DeleteAsync(Guid id)
    {
        var category = await _uow.Categories.GetByIdWithProductsAsync(id)
            ?? throw new NotFoundException("Kategori bulunamadi.");
        if (category.Products.Count > 0)
            throw new ValidationException("Bu kategoride urunler var, once urunleri tasiyin veya silin.");
        await _uow.Categories.DeleteAsync(category);
        await _uow.SaveChangesAsync();
    }
}
