namespace TripSplit.Service.DTOs;

public record CreateActivityDto(
    string Title,
    string? Description,
    string Category,
    decimal? Cost,
    DateTime StartTime,
    DateTime? EndTime,
    string? Location,
    double? Latitude,
    double? Longitude
);

public record ActivityResponseDto(
    int Id,
    string Title,
    string? Description,
    string Category,
    decimal? Cost,
    DateTime StartTime,
    DateTime? EndTime,
    string? Location,
    double? Latitude,
    double? Longitude,
    int TripId,
    int CreatedByUserId,
    DateTime CreatedAt
);
