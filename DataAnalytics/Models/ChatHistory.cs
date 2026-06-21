namespace DataAnalytics.Models;

public class ChatHistory
{
    public int Id { get; set; }
    public int? DatasetId { get; set; }
    public Dataset? Dataset { get; set; }
    public string? UserId { get; set; }
    public ApplicationUser? User { get; set; }
    public string Question { get; set; } = string.Empty;
    public string Answer { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
