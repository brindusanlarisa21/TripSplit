namespace TripSplit.Service.DTOs;

public record CreateTripDto(
    string Title,
    string? Description,
    string Destination,
    DateTime StartDate,
    DateTime EndDate,
    string? CoverImageUrl,
    decimal? Budget = null,
    string Currency = "EUR"
);

public record UpdateTripDto(
    string Title,
    string? Description,
    string Destination,
    DateTime StartDate,
    DateTime EndDate,
    string? CoverImageUrl,
    decimal? Budget = null,
    string Currency = "EUR"
);

public record TripResponseDto(
    int Id,
    string Title,
    string? Description,
    string Destination,
    DateTime StartDate,
    DateTime EndDate,
    string? CoverImageUrl,
    decimal? Budget,
    string Currency,
    DateTime CreatedAt,
    int CreatedByUserId,
    List<TripMemberDto> Members
);

public record TripMemberDto(
    int UserId,
    string Name,
    string Email,
    string? AvatarUrl,
    string Role
);