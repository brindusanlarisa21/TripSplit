namespace TripSplit.Common.Models;

public class TripDocument
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public string Title { get; set; } = string.Empty;
    /// <summary>flight, stay, ticket, passport, other</summary>
    public string Kind { get; set; } = "other";
    public string? Note { get; set; }

    /// <summary>A link to something hosted elsewhere. Mutually exclusive in
    /// practice with an uploaded file, though nothing forbids both.</summary>
    public string? FileUrl { get; set; }

    /// <summary>Name on disk — generated, never the name the user sent, so an
    /// uploaded file cannot escape its directory or overwrite another.</summary>
    public string? StoredFileName { get; set; }
    /// <summary>What it was called when uploaded; used for the download name.</summary>
    public string? OriginalFileName { get; set; }
    public string? ContentType { get; set; }
    public long? SizeBytes { get; set; }

    /// <summary>Set when the document belongs to one activity — a booking
    /// confirmation, a ticket. Null for papers that concern the whole trip.</summary>
    public int? ActivityId { get; set; }

    /// <summary>For documents that expire (e.g. a passport) — drives the alert badge.</summary>
    public DateTime? ExpiresAt { get; set; }
    public int? OwnerUserId { get; set; }
    public int UploadedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Trip Trip { get; set; } = null!;
    public Activity? Activity { get; set; }
    public User? OwnerUser { get; set; }
    public User UploadedBy { get; set; } = null!;
}
