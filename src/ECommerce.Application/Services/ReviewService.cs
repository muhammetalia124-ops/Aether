using ECommerce.Application.DTOs;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class ReviewService : IReviewService
{
    private readonly IUnitOfWork _uow;

    public ReviewService(IUnitOfWork uow) => _uow = uow;

    public async Task CreateAsync(Guid userId, Guid productId, CreateReviewDto dto)
    {
        if (dto.Rating is < 1 or > 5)
            throw new ValidationException("Puan 1 ile 5 yildiz arasinda olmalidir.");
        if (string.IsNullOrWhiteSpace(dto.Comment))
            throw new ValidationException("Yorum metni bos olamaz.");

        var product = await _uow.Products.GetByIdAsync(productId)
            ?? throw new NotFoundException("Urun bulunamadi.");

        var delivered = await _uow.Orders.HasDeliveredOrderForProductAsync(userId, productId);
        if (!delivered)
            throw new ForbiddenException("Sadece bu urunu satin alip teslim alan kullaniciyor yorum yazabilir.");

        var existing = await _uow.Reviews.GetUserReviewAsync(userId, productId);
        if (existing != null)
            throw new ConflictException("Bu urune zaten yorum yaptiniz.");

        await _uow.Reviews.AddAsync(new Review
        {
            ProductId = productId,
            UserId = userId,
            Rating = dto.Rating,
            Comment = dto.Comment.Trim()
        });
        await _uow.SaveChangesAsync();
    }
}
