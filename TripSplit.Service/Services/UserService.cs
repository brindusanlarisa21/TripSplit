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

    public async Task<ProfileResponseDto> GetProfileAsync(int userId)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new Exception("User not found.");
        return new ProfileResponseDto(user.Name, user.Email, user.PaymentLink);
    }

    public async Task<ProfileResponseDto> UpdateProfileAsync(int userId, UpdateProfileDto dto)
    {
        var user = await _db.Users.FindAsync(userId)
            ?? throw new Exception("User not found.");

        user.Name = dto.Name.Trim();
        if (dto.PaymentLink != null)
            user.PaymentLink = dto.PaymentLink.Trim() == "" ? null : dto.PaymentLink.Trim();
        await _db.SaveChangesAsync();
        return new ProfileResponseDto(user.Name, user.Email, user.PaymentLink);
    }
}
