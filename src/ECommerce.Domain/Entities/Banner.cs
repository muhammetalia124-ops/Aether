namespace ECommerce.Domain.Entities;

public class Banner
{
    public Guid Id { get; set; }
    public string Title { get; set; } = default!;
    public string? Subtitle { get; set; }
    public string ImageUrl { get; set; } = default!;
    public string? LinkUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
