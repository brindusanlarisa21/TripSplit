namespace TripSplit.Service.DTOs;

// ---- Invites ----

public record InviteResponseDto(
    string Token,
    string Url,
    string Code,
    DateTime ExpiresAt
);

public record InvitePreviewDto(
    int TripId,
    string TripTitle,
    string Destination,
    DateTime StartDate,
    DateTime EndDate,
    int MemberCount,
    string InvitedByName
);

// ---- Checklist ----

public record CreateChecklistItemDto(string Text, int? AssignedUserId);

/// <summary>
/// Every field is optional; only what is supplied changes. `Unassign` exists
/// because a null AssignedUserId cannot say whether the caller means "leave it
/// alone" or "make this everyone's".
/// </summary>
public record UpdateChecklistItemDto(string? Text, bool? Done, int? AssignedUserId, bool? Unassign = null);

public record ChecklistItemDto(
    int Id,
    string Text,
    bool Done,
    int? AssignedUserId,
    string? AssignedUserName,
    int SortOrder
);

// ---- Documents ----

public record CreateDocumentDto(
    string Title,
    string Kind,
    string? Note,
    string? FileUrl,
    DateTime? ExpiresAt,
    int? OwnerUserId,
    int? ActivityId = null
);

public record DocumentDto(
    int Id,
    string Title,
    string Kind,
    string? Note,
    string? FileUrl,
    DateTime? ExpiresAt,
    int? OwnerUserId,
    string? OwnerUserName,
    bool IsExpiringSoon,
    DateTime CreatedAt,
    int? ActivityId,
    string? ActivityTitle,
    /// <summary>Set when a file was uploaded; the client downloads it from
    /// /trips/{tripId}/documents/{id}/file rather than reading a path.</summary>
    string? OriginalFileName,
    long? SizeBytes
);
