using ECommerce.Application.DTOs;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class ReviewService : IReviewService
{
    private readonly IUnitOfWork _uow;

    public ReviewService(IUnitOfWork uow) => _uow = uow;

    public async Task UpdateAsync(Guid userId, Guid reviewId, UpdateReviewDto dto)
    {
        Validate(dto.Rating, dto.Comment);
        var review = await _uow.Reviews.GetByIdAsync(reviewId) ?? throw new NotFoundException("Yorum bulunamadi.");
        if (review.UserId != userId) throw new ForbiddenException("Yalnizca kendi yorumunuzu duzenleyebilirsiniz.");
        review.Rating = dto.Rating;
        review.Comment = dto.Comment.Trim();
        review.UpdatedAt = DateTime.UtcNow;
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid userId, Guid reviewId, bool isAdmin)
    {
        var review = await _uow.Reviews.GetByIdAsync(reviewId) ?? throw new NotFoundException("Yorum bulunamadi.");
        if (!isAdmin && review.UserId != userId) throw new ForbiddenException("Yalnizca kendi yorumunuzu silebilirsiniz.");
        await _uow.Reviews.DeleteAsync(review);
        await _uow.SaveChangesAsync();
    }

    private static void Validate(int rating, string comment)
    {
        if (rating is < 1 or > 5) throw new ValidationException("Puan 1 ile 5 yildiz arasinda olmalidir.");
        if (string.IsNullOrWhiteSpace(comment)) throw new ValidationException("Yorum metni bos olamaz.");
        if (comment.Trim().Length > 2000) throw new ValidationException("Yorum en fazla 2000 karakter olabilir.");
    }

    public async Task CreateAsync(Guid userId, Guid productId, CreateReviewDto dto)
    {
        Validate(dto.Rating, dto.Comment);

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
