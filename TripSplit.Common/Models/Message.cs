namespace TripSplit.Common.Models;

public class Message
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public int UserId { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;

    public Trip Trip { get; set; } = null!;
    public User User { get; set; } = null!;
}
