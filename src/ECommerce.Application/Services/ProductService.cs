using ECommerce.Application.DTOs;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class ProductService : IProductService
{
    private const int LowStockThreshold = 5;
    private readonly IUnitOfWork _uow;

    public ProductService(IUnitOfWork uow) => _uow = uow;

    public async Task<ProductListResult> GetListAsync(ProductQueryDto q)
    {
        if (q.Page < 1) q = q with { Page = 1 };
        if (q.PageSize < 1 || q.PageSize > 100) q = q with { PageSize = 12 };
        return await _uow.Products.GetPagedAsync(q) is var (items, total)
            ? new ProductListResult(
                items.Select(p => new ProductDto(
                    p.Id, p.Name, p.Description, p.Price, p.Stock, p.IsFeatured,
                    p.CategoryId, p.Category.Name, p.CreatedAt,
                    p.Reviews.Count == 0 ? 0 : Math.Round(p.Reviews.Average(r => r.Rating), 1),
                    p.Reviews.Count,
                    p.Images.OrderBy(i => i.SortOrder)
                        .Select(i => new ProductImageDto(i.Id, i.Url, i.IsCover, i.SortOrder)).ToList()))
                    .ToList(),
                total)
            : throw new InvalidOperationException();
    }

    public async Task<ProductDetailDto> GetByIdAsync(Guid id)
    {
        var product = await _uow.Products.GetDetailAsync(id)
            ?? throw new NotFoundException("Urun bulunamadi.");
        var reviews = product.Reviews.OrderByDescending(r => r.CreatedAt).ToList();
        return new ProductDetailDto(
            product.Id, product.Name, product.Description, product.Price, product.Stock,
            product.IsFeatured, product.CategoryId, product.Category.Name,
            reviews.Count == 0 ? 0 : Math.Round(reviews.Average(r => r.Rating), 1),
            reviews.Count,
            product.Images.OrderBy(i => i.SortOrder).Select(i => new ProductImageDto(i.Id, i.Url, i.IsCover, i.SortOrder)).ToList(),
            reviews.Select(r => new ReviewDto(r.Id, r.ProductId, r.UserId, r.User.FullName, r.Rating, r.Comment, r.CreatedAt, r.UpdatedAt)).ToList());
    }

    public async Task<ProductDto> CreateAsync(CreateProductDto dto) => await SaveProductAsync(dto);

    public async Task<ProductDto> UpdateAsync(Guid id, UpdateProductDto dto)
    {
        var product = await _uow.Products.GetByIdWithImagesAsync(id)
            ?? throw new NotFoundException("Urun bulunamadi.");
        ValidateProduct(dto.Name, dto.Price, dto.Stock);
        product.Name = dto.Name.Trim();
        product.Description = dto.Description ?? string.Empty;
        product.Price = dto.Price;
        product.Stock = dto.Stock;
        product.IsFeatured = dto.IsFeatured;
        product.IsActive = dto.IsActive;
        product.CategoryId = dto.CategoryId;
        ReplaceImages(product, dto.Images ?? new List<CreateProductImageDto>());
        await _uow.SaveChangesAsync();
        return await MapToDtoAsync(product.Id);
    }

    public async Task QuickUpdateAsync(Guid id, QuickUpdateProductDto dto)
    {
        if (dto.Price < 0) throw new ValidationException("Fiyat sifirdan kucuk olamaz.");
        if (dto.Stock < 0) throw new ValidationException("Stok sifirdan kucuk olamaz.");
        var product = await _uow.Products.GetByIdAsync(id)
            ?? throw new NotFoundException("Urun bulunamadi.");
        product.Price = dto.Price;
        product.Stock = dto.Stock;
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var product = await _uow.Products.GetByIdWithImagesAsync(id)
            ?? throw new NotFoundException("Urun bulunamadi.");
        if (product.OrderItems.Count > 0)
        {
            product.IsActive = false;
            await _uow.SaveChangesAsync();
            return;
        }
        await _uow.Products.DeleteAsync(product);
        await _uow.SaveChangesAsync();
    }

    private async Task<ProductDto> SaveProductAsync(CreateProductDto dto)
    {
        ValidateProduct(dto.Name, dto.Price, dto.Stock);
        var category = await _uow.Categories.GetByIdAsync(dto.CategoryId)
            ?? throw new ValidationException("Gecerli bir kategori secin.");
        var product = new Product
        {
            Name = dto.Name.Trim(),
            Description = dto.Description ?? string.Empty,
            Price = dto.Price,
            Stock = dto.Stock,
            IsFeatured = dto.IsFeatured,
            CategoryId = category.Id,
            Images = dto.Images?.Select(i => new ProductImage
            {
                Url = i.Url,
                IsCover = i.IsCover,
                SortOrder = i.SortOrder
            }).ToList() ?? new List<ProductImage>()
        };
        EnsureSingleCover(product.Images);
        await _uow.Products.AddAsync(product);
        await _uow.SaveChangesAsync();
        return await MapToDtoAsync(product.Id);
    }

    private static void ValidateProduct(string name, decimal price, int stock)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ValidationException("Urun adi zorunludur.");
        if (price < 0) throw new ValidationException("Fiyat sifirdan kucuk olamaz.");
        if (stock < 0) throw new ValidationException("Stok sifirdan kucuk olamaz.");
    }

    private static void EnsureSingleCover(ICollection<ProductImage> images)
    {
        var coverSet = false;
        foreach (var img in images.OrderBy(i => i.SortOrder))
        {
            if (img.IsCover && coverSet) img.IsCover = false;
            if (img.IsCover) coverSet = true;
        }
        if (!coverSet && images.Count > 0)
            images.OrderBy(i => i.SortOrder).First().IsCover = true;
    }

    private void ReplaceImages(Product product, List<CreateProductImageDto> images)
    {
        product.Images.Clear();
        foreach (var i in images)
            product.Images.Add(new ProductImage { Url = i.Url, IsCover = i.IsCover, SortOrder = i.SortOrder });
        EnsureSingleCover(product.Images);
    }

    private async Task<ProductDto> MapToDtoAsync(Guid id)
    {
        var p = await _uow.Products.GetDetailAsync(id)
            ?? throw new NotFoundException("Urun bulunamadi.");
        var reviews = p.Reviews.ToList();
        return new ProductDto(
            p.Id, p.Name, p.Description, p.Price, p.Stock, p.IsFeatured, p.CategoryId, p.Category.Name,
            p.CreatedAt,
            reviews.Count == 0 ? 0 : Math.Round(reviews.Average(r => r.Rating), 1), reviews.Count,
            p.Images.OrderBy(i => i.SortOrder).Select(i => new ProductImageDto(i.Id, i.Url, i.IsCover, i.SortOrder)).ToList());
    }

    public static bool IsLowStock(int stock) => stock < LowStockThreshold;
}
