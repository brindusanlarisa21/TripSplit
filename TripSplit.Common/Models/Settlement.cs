using TripSplit.Common.Enums;

namespace TripSplit.Common.Models;

public class Settlement
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public int FromUserId { get; set; }
    public int ToUserId { get; set; }
    public decimal Amount { get; set; }
    public SettlementMethod Method { get; set; }
    public string? StripePaymentIntentId { get; set; }
    public SettlementStatus Status { get; set; } = SettlementStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Trip Trip { get; set; } = null!;
    public User FromUser { get; set; } = null!;
    public User ToUser { get; set; } = null!;
}
