using TripSplit.Service.DTOs;

namespace TripSplit.Service.Interfaces;

public interface IUserService
{
    Task<List<UserSearchResultDto>> SearchUsersAsync(string query, int requestingUserId);
    Task<ProfileResponseDto> GetProfileAsync(int userId);
    Task<ProfileResponseDto> UpdateProfileAsync(int userId, UpdateProfileDto dto);
}
