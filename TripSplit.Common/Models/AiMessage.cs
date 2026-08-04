namespace TripSplit.Common.Models;

/// <summary>
/// One turn of the assistant conversation. The thread is per user per trip —
/// the assistant is a personal helper, not a shared channel like the trip chat.
/// </summary>
public class AiMessage
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public int UserId { get; set; }
    /// <summary>"user" or "assistant"</summary>
    public string Role { get; set; } = "user";
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Trip Trip { get; set; } = null!;
    public User User { get; set; } = null!;
}
