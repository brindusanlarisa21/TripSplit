using TripSplit.Service.DTOs;

namespace TripSplit.Service.Interfaces;

public interface IUserService
{
    Task<List<UserSearchResultDto>> SearchUsersAsync(string query, int requestingUserId);
}
