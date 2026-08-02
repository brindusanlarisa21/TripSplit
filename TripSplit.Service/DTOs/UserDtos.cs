namespace TripSplit.Service.DTOs;

public record UserSearchResultDto(int Id, string Name, string Email, string? AvatarUrl);
public record UpdateProfileDto(string Name, string? PaymentLink);
public record ProfileResponseDto(string Name, string Email, string? PaymentLink);
