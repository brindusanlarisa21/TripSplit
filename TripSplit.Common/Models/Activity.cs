using TripSplit.Common.Enums;

namespace TripSplit.Common.Models;

public class Activity
{
    public Activity() { }

    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ActivityCategory Category { get; set; } = ActivityCategory.Sight;
    public decimal? Cost { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public string? Location { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int TripId { get; set; }
    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Trip Trip { get; set; } = null!;
    public User CreatedBy { get; set; } = null!;
}