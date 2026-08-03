namespace TripSplit.Common.Models;

public class TripInvite
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public string Token { get; set; } = string.Empty;
    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public bool Revoked { get; set; }

    public Trip Trip { get; set; } = null!;
    public User CreatedBy { get; set; } = null!;
}
