using TripSplit.Service.DTOs;

namespace TripSplit.Service.Interfaces;

public interface ITripService
{
    Task<TripResponseDto> CreateTripAsync(CreateTripDto dto, int userId);
    Task<List<TripResponseDto>> GetUserTripsAsync(int userId);
    Task<TripResponseDto> GetTripByIdAsync(int tripId, int userId);
    Task<TripResponseDto> UpdateTripAsync(int tripId, UpdateTripDto dto, int userId);
    Task DeleteTripAsync(int tripId, int userId);
    Task AddMemberAsync(int tripId, string email, int requestingUserId);
    Task RemoveMemberAsync(int tripId, int memberUserId, int requestingUserId);
}