namespace TripSplit.Common.Models;

public class ChecklistItem
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool Done { get; set; }
    public int? AssignedUserId { get; set; }
    public int SortOrder { get; set; }
    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Trip Trip { get; set; } = null!;
    public User? AssignedUser { get; set; }
    public User CreatedBy { get; set; } = null!;
}
