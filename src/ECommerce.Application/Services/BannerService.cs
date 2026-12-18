using ECommerce.Application.DTOs;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class BannerService : IBannerService
{
    private readonly IUnitOfWork _uow;

    public BannerService(IUnitOfWork uow) => _uow = uow;

    public async Task<List<BannerDto>> GetActiveAsync()
    {
        var banners = await _uow.Banners.FindAsync(b => b.IsActive);
        return banners.OrderBy(b => b.SortOrder).Select(Map).ToList();
    }

    public async Task<List<BannerDto>> GetAllAsync()
    {
        var banners = await _uow.Banners.GetAllAsync();
        return banners.OrderBy(b => b.SortOrder).Select(Map).ToList();
    }

    public async Task<BannerDto> CreateAsync(SaveBannerDto dto)
    {
        var banner = new Banner
        {
            Title = dto.Title.Trim(),
            Subtitle = dto.Subtitle,
            ImageUrl = dto.ImageUrl,
            LinkUrl = dto.LinkUrl,
            IsActive = dto.IsActive,
            SortOrder = dto.SortOrder
        };
        await _uow.Banners.AddAsync(banner);
        await _uow.SaveChangesAsync();
        return Map(banner);
    }

    public async Task UpdateAsync(Guid id, SaveBannerDto dto)
    {
        var banner = await _uow.Banners.GetByIdAsync(id)
            ?? throw new NotFoundException("Banner bulunamadi.");
        banner.Title = dto.Title.Trim();
        banner.Subtitle = dto.Subtitle;
        banner.ImageUrl = dto.ImageUrl;
        banner.LinkUrl = dto.LinkUrl;
        banner.IsActive = dto.IsActive;
        banner.SortOrder = dto.SortOrder;
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var banner = await _uow.Banners.GetByIdAsync(id)
            ?? throw new NotFoundException("Banner bulunamadi.");
        await _uow.Banners.DeleteAsync(banner);
        await _uow.SaveChangesAsync();
    }

    internal static BannerDto Map(Banner b) =>
        new(b.Id, b.Title, b.Subtitle, b.ImageUrl, b.LinkUrl, b.IsActive, b.SortOrder);
}
