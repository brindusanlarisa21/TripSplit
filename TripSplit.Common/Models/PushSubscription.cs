namespace TripSplit.Common.Models;

/// <summary>
/// One browser's Web Push registration for one user. A person using the app
/// on both their phone and laptop gets two rows, and each is pushed to
/// separately — there is no single "device" concept to key on.
/// </summary>
public class PushSubscription
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>The push service URL the browser gave us — unique per subscription.</summary>
    public string Endpoint { get; set; } = string.Empty;
    public string P256dh { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
