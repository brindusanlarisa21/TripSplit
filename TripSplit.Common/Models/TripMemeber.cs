using TripSplit.Common.Enums;

namespace TripSplit.Common.Models;

public class TripMember
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public int UserId { get; set; }
    public TripRole Role { get; set; } = TripRole.Member;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Trip Trip { get; set; } = null!;
    public User User { get; set; } = null!;
}