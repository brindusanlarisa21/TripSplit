using Microsoft.EntityFrameworkCore;
using TripSplit.Common.Enums;
using TripSplit.Common.Models;
using TripSplit.Service.Data;
using TripSplit.Service.DTOs;
using TripSplit.Service.Interfaces;

namespace TripSplit.Service.Services;

public class ActivityService : IActivityService
{
    private readonly AppDbContext _db;

    public ActivityService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<ActivityResponseDto>> GetTripActivitiesAsync(int tripId, int userId)
    {
        await EnsureMemberAsync(tripId, userId);

        var activities = await _db.Activities
            .Where(a => a.TripId == tripId)
            .OrderBy(a => a.StartTime)
            .ToListAsync();

        return activities.Select(MapToDto).ToList();
    }

    public async Task<ActivityResponseDto> CreateActivityAsync(int tripId, CreateActivityDto dto, int userId)
    {
        await EnsureMemberAsync(tripId, userId);

        if (!Enum.TryParse<ActivityCategory>(dto.Category, true, out var category))
            throw new Exception("Invalid category.");

        var activity = new Activity
        {
            TripId = tripId,
            Title = dto.Title,
            Description = dto.Description,
            Category = category,
            Cost = dto.Cost,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Location = dto.Location,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            CreatedByUserId = userId,
        };

        _db.Activities.Add(activity);
        await _db.SaveChangesAsync();

        return MapToDto(activity);
    }

    public async Task<ActivityResponseDto> UpdateActivityAsync(int tripId, int activityId, CreateActivityDto dto, int userId)
    {
        var activity = await FindEditableAsync(tripId, activityId, userId, "edit");

        if (!Enum.TryParse<ActivityCategory>(dto.Category, true, out var category))
            throw new Exception("Invalid category.");

        activity.Title = dto.Title;
        activity.Description = dto.Description;
        activity.Category = category;
        activity.Cost = dto.Cost;
        activity.StartTime = dto.StartTime;
        activity.EndTime = dto.EndTime;
        activity.Location = dto.Location;
        activity.Latitude = dto.Latitude;
        activity.Longitude = dto.Longitude;

        await _db.SaveChangesAsync();
        return MapToDto(activity);
    }

    public async Task DeleteActivityAsync(int tripId, int activityId, int userId)
    {
        var activity = await FindEditableAsync(tripId, activityId, userId, "delete");

        _db.Activities.Remove(activity);
        await _db.SaveChangesAsync();
    }

    /// <summary>Loads an activity the caller is allowed to change: its creator, or a trip admin.</summary>
    private async Task<Activity> FindEditableAsync(int tripId, int activityId, int userId, string action)
    {
        await EnsureMemberAsync(tripId, userId);

        var activity = await _db.Activities
            .FirstOrDefaultAsync(a => a.Id == activityId && a.TripId == tripId)
            ?? throw new Exception("Activity not found.");

        if (activity.CreatedByUserId == userId) return activity;

        var member = await _db.TripMembers
            .FirstOrDefaultAsync(m => m.TripId == tripId && m.UserId == userId)
            ?? throw new Exception("Access denied.");

        if (member.Role != TripRole.Admin)
            throw new Exception($"Only the creator or a trip admin can {action} this activity.");

        return activity;
    }

    private async Task EnsureMemberAsync(int tripId, int userId)
    {
        var isMember = await _db.TripMembers.AnyAsync(m => m.TripId == tripId && m.UserId == userId);
        if (!isMember)
            throw new Exception("Access denied.");
    }

    private static ActivityResponseDto MapToDto(Activity a) => new(
        a.Id,
        a.Title,
        a.Description,
        a.Category.ToString(),
        a.Cost,
        a.StartTime,
        a.EndTime,
        a.Location,
        a.Latitude,
        a.Longitude,
        a.TripId,
        a.CreatedByUserId,
        a.CreatedAt
    );
}
