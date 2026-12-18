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
            .Select(c => new CategoryDto(c.Id, c.Name, c.Name.Equals("Arşiv", StringComparison.OrdinalIgnoreCase) ? c.Products.Count : c.Products.Count(p => p.IsActive), c.ImageUrl))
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
            ?? throw new NotFoundException("Kategori bulunamadı.");

        // Arşiv sistem kategorisidir. İçindeki sipariş geçmişine bağlı pasif ürünler
        // korunur; kategori silinip her seferinde yeniden oluşturulmaz.
        if (category.Name.Equals("Arşiv", StringComparison.OrdinalIgnoreCase))
            throw new ValidationException("Arşiv kategorisi sistem tarafından kullanılır ve silinemez.");

        if (category.Products.Any(p => p.IsActive))
            throw new ValidationException("Bu kategoride satışta olan ürünler var. Önce ürünleri başka kategoriye taşıyın veya satıştan kaldırın.");

        if (category.Products.Count > 0)
        {
            var allCategories = await _uow.Categories.GetAllWithCountsAsync();
            var archive = allCategories.FirstOrDefault(c => c.Name.Equals("Arşiv", StringComparison.OrdinalIgnoreCase));
            Category archiveCategory;
            if (archive == null)
            {
                archiveCategory = new Category { Name = "Arşiv" };
                await _uow.Categories.AddAsync(archiveCategory);
                await _uow.SaveChangesAsync();
            }
            else
            {
                archiveCategory = await _uow.Categories.GetByIdWithProductsAsync(archive.Id)
                    ?? throw new InvalidOperationException("Arşiv kategorisi bulunamadı.");
            }

            foreach (var product in category.Products)
                product.CategoryId = archiveCategory.Id;
        }

        await _uow.Categories.DeleteAsync(category);
        await _uow.SaveChangesAsync();
    }
}
