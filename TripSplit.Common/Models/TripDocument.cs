namespace TripSplit.Common.Models;

public class TripDocument
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public string Title { get; set; } = string.Empty;
    /// <summary>flight, stay, ticket, passport, other</summary>
    public string Kind { get; set; } = "other";
    public string? Note { get; set; }
    public string? FileUrl { get; set; }
    /// <summary>For documents that expire (e.g. a passport) — drives the alert badge.</summary>
    public DateTime? ExpiresAt { get; set; }
    public int? OwnerUserId { get; set; }
    public int UploadedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Trip Trip { get; set; } = null!;
    public User? OwnerUser { get; set; }
    public User UploadedBy { get; set; } = null!;
}
