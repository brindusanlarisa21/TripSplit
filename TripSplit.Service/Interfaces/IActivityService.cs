using TripSplit.Service.DTOs;

namespace TripSplit.Service.Interfaces;

public interface IActivityService
{
    Task<List<ActivityResponseDto>> GetTripActivitiesAsync(int tripId, int userId);
    Task<ActivityResponseDto> CreateActivityAsync(int tripId, CreateActivityDto dto, int userId);
    Task<ActivityResponseDto> UpdateActivityAsync(int tripId, int activityId, CreateActivityDto dto, int userId);
    Task DeleteActivityAsync(int tripId, int activityId, int userId);
}
