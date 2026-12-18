namespace ECommerce.Domain.Entities;

public class Coupon
{
    public Guid Id { get; set; }
    public string Code { get; set; } = default!;
    public string DiscountType { get; set; } = DiscountTypes.Percentage;
    public decimal Value { get; set; }
    public decimal MinCartTotal { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
