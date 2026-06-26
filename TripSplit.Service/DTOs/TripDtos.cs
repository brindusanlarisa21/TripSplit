namespace TripSplit.Service.DTOs;

public record CreateTripDto(
    string Title,
    string? Description,
    string Destination,
    DateTime StartDate,
    DateTime EndDate,
    string? CoverImageUrl
);

public record UpdateTripDto(
    string Title,
    string? Description,
    string Destination,
    DateTime StartDate,
    DateTime EndDate,
    string? CoverImageUrl
);

public record TripResponseDto(
    int Id,
    string Title,
    string? Description,
    string Destination,
    DateTime StartDate,
    DateTime EndDate,
    string? CoverImageUrl,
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