using ECommerce.Application.DTOs;
using ECommerce.Application.Exceptions;
using ECommerce.Application.Interfaces;
using ECommerce.Domain.Entities;

namespace ECommerce.Application.Services;

public class CouponService : ICouponService
{
    private readonly IUnitOfWork _uow;

    public CouponService(IUnitOfWork uow) => _uow = uow;

    public async Task<List<CouponDto>> GetAllAsync()
    {
        var coupons = await _uow.Coupons.GetAllAsync();
        return coupons.OrderByDescending(c => c.CreatedAt).Select(c => Map(c, c.Category?.Name)).ToList();
    }

    public async Task<CouponDto> CreateAsync(SaveCouponDto dto)
    {
        Validate(dto);
        if (dto.CategoryId.HasValue && await _uow.Categories.GetByIdAsync(dto.CategoryId.Value) == null)
            throw new ValidationException("Geçerli bir kategori seçin.");
        var code = dto.Code.Trim().ToUpperInvariant();
        var existing = await _uow.Coupons.GetByCodeAsync(code);
        if (existing != null)
            throw new ConflictException("Bu kupon kodu zaten mevcut.");
        var coupon = new Coupon
        {
            Code = code,
            DiscountType = dto.DiscountType,
            Value = dto.Value,
            MinCartTotal = dto.MinCartTotal,
            ExpiresAt = dto.ExpiresAt,
            IsActive = dto.IsActive,
            CategoryId = dto.CategoryId
        };
        await _uow.Coupons.AddAsync(coupon);
        await _uow.SaveChangesAsync();
        return Map(coupon, dto.CategoryId.HasValue ? (await _uow.Categories.GetByIdAsync(dto.CategoryId.Value))?.Name : null);
    }

    public async Task UpdateAsync(Guid id, SaveCouponDto dto)
    {
        Validate(dto);
        if (dto.CategoryId.HasValue && await _uow.Categories.GetByIdAsync(dto.CategoryId.Value) == null)
            throw new ValidationException("Geçerli bir kategori seçin.");
        var coupon = await _uow.Coupons.GetByIdAsync(id)
            ?? throw new NotFoundException("Kupon bulunamadi.");
        var code = dto.Code.Trim().ToUpperInvariant();
        var existing = await _uow.Coupons.GetByCodeAsync(code);
        if (existing != null && existing.Id != id)
            throw new ConflictException("Bu kupon kodu baska bir kuponda kullaniliyor.");
        coupon.Code = code;
        coupon.DiscountType = dto.DiscountType;
        coupon.Value = dto.Value;
        coupon.MinCartTotal = dto.MinCartTotal;
        coupon.ExpiresAt = dto.ExpiresAt;
        coupon.IsActive = dto.IsActive;
        coupon.CategoryId = dto.CategoryId;
        await _uow.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var coupon = await _uow.Coupons.GetByIdAsync(id)
            ?? throw new NotFoundException("Kupon bulunamadi.");
        await _uow.Coupons.DeleteAsync(coupon);
        await _uow.SaveChangesAsync();
    }

    public async Task<CouponPreviewDto> ValidateAsync(string? code, decimal cartTotal, List<CouponItemRequestDto>? items = null)
    {
        if (string.IsNullOrWhiteSpace(code))
            return new CouponPreviewDto(0, string.Empty, "Kupon kodu girilmedi.", false);
        var coupon = await _uow.Coupons.GetByCodeAsync(code.Trim().ToUpperInvariant());
        if (coupon?.CategoryId != null && (items == null || items.Count == 0))
            return new CouponPreviewDto(0, coupon.Code, "Kategoriye özel kupon için sepet ürünleri gereklidir.", false);
        if (items != null && items.Any(i => i.Quantity < 1))
            return new CouponPreviewDto(0, coupon?.Code ?? code, "Ürün adetleri geçersiz.", false);
        if (items != null && items.Count > 0)
        {
            var products = await _uow.Products.GetByIdsAsync(items.Select(i => i.ProductId).Distinct().ToList());
            var categoryName = coupon?.CategoryId is Guid categoryId
                ? (await _uow.Categories.GetByIdAsync(categoryId))?.Name : null;
            var serverTotal = items.Where(i => products.Any(p => p.Id == i.ProductId))
                .Sum(i => products.First(p => p.Id == i.ProductId).Price * i.Quantity);
            return ValidateForItems(coupon, products, items, serverTotal, code, categoryName);
        }
        return Validate(coupon, cartTotal, code);
    }

    public static CouponPreviewDto Validate(Coupon? coupon, decimal cartTotal, string? inputCode = null, string? categoryName = null)
    {
        if (coupon == null || !coupon.IsActive)
            return new CouponPreviewDto(0, inputCode ?? string.Empty, "Kupon bulunamadi veya pasif.", false);
        if (coupon.ExpiresAt.HasValue && coupon.ExpiresAt.Value < DateTime.UtcNow)
            return new CouponPreviewDto(0, coupon.Code, "Kuponun son kullanma tarihi gecmis.", false);
        if (cartTotal < coupon.MinCartTotal)
            return new CouponPreviewDto(0, coupon.Code,
                $"Bu kupon için minimum {(categoryName == null ? "sepet" : categoryName + " kategorisi")} tutarı {coupon.MinCartTotal:0.00} TL olmalıdır.", false);
        var discount = CalculateDiscount(coupon, cartTotal);
        return new CouponPreviewDto(discount, coupon.Code, $"Kupon uygulandi: {coupon.Code}", true);
    }


    public static CouponPreviewDto ValidateForItems(Coupon? coupon, List<Product> products,
        List<CouponItemRequestDto> items, decimal cartTotal, string? inputCode = null, string? categoryName = null)
    {
        if (coupon?.CategoryId is Guid categoryId)
        {
            var map = products.ToDictionary(p => p.Id);
            var eligible = items.Where(i => map.ContainsKey(i.ProductId) && map[i.ProductId].CategoryId == categoryId)
                .Sum(i => map[i.ProductId].Price * i.Quantity);
            if (eligible <= 0)
                return new CouponPreviewDto(0, coupon.Code,
                    $"Bu kupon sadece {categoryName ?? "seçili kategori"} kategorisindeki ürünlerde geçerlidir.", false);
            return Validate(coupon, eligible, inputCode, categoryName);
        }
        return Validate(coupon, cartTotal, inputCode, categoryName);
    }

    public static decimal CalculateDiscount(Coupon coupon, decimal cartTotal) =>
        coupon.DiscountType == DiscountTypes.Percentage
            ? Math.Round(cartTotal * coupon.Value / 100m, 2)
            : Math.Min(coupon.Value, cartTotal);

    private static void Validate(SaveCouponDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Code))
            throw new ValidationException("Kupon kodu zorunludur.");
        if (dto.DiscountType != DiscountTypes.Percentage && dto.DiscountType != DiscountTypes.Fixed)
            throw new ValidationException("Indirim turu gecersiz.");
        if (dto.Value <= 0)
            throw new ValidationException("Indirim degeri sifirdan buyuk olmalidir.");
        if (dto.DiscountType == DiscountTypes.Percentage && dto.Value > 100)
            throw new ValidationException("Yuzde indirimi 100'den buyuk olamaz.");
        if (dto.MinCartTotal < 0)
            throw new ValidationException("Minimum sepet tutari sifirdan kucuk olamaz.");
    }

    internal static CouponDto Map(Coupon c, string? categoryName) =>
        new(c.Id, c.Code, c.DiscountType, c.Value, c.MinCartTotal, c.ExpiresAt, c.IsActive, c.CategoryId, categoryName);
}
