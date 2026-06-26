using Microsoft.EntityFrameworkCore;
using TripSplit.Service.Data;
using TripSplit.Service.DTOs;
using TripSplit.Service.Interfaces;

namespace TripSplit.Service.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _db;

    public UserService(AppDbContext db) => _db = db;

    public async Task<List<UserSearchResultDto>> SearchUsersAsync(string query, int requestingUserId)
    {
        var q = query.Trim().ToLower();
        return await _db.Users
            .Where(u => u.Id != requestingUserId &&
                        (u.Name.ToLower().Contains(q) || u.Email.ToLower().Contains(q)))
            .OrderBy(u => u.Name)
            .Take(10)
            .Select(u => new UserSearchResultDto(u.Id, u.Name, u.Email, u.AvatarUrl))
            .ToListAsync();
    }
}
