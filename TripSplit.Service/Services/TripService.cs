using Microsoft.EntityFrameworkCore;
using TripSplit.Common.Enums;
using TripSplit.Common.Models;
using TripSplit.Service.Data;
using TripSplit.Service.DTOs;
using TripSplit.Service.Interfaces;

namespace TripSplit.Service.Services;

public class TripService : ITripService
{
    private readonly AppDbContext _db;

    public TripService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<TripResponseDto> CreateTripAsync(CreateTripDto dto, int userId)
    {
        var trip = new Trip
        {
            Title = dto.Title,
            Description = dto.Description,
            Destination = dto.Destination,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            CoverImageUrl = dto.CoverImageUrl,
            Budget = dto.Budget,
            Currency = string.IsNullOrWhiteSpace(dto.Currency) ? "EUR" : dto.Currency,
            CreatedByUserId = userId
        };

        _db.Trips.Add(trip);
        await _db.SaveChangesAsync();

        // adauga creatorul ca Admin
        var member = new TripMember
        {
            TripId = trip.Id,
            UserId = userId,
            Role = TripRole.Admin
        };

        _db.TripMembers.Add(member);
        await _db.SaveChangesAsync();

        return await GetTripByIdAsync(trip.Id, userId);
    }

    public async Task<List<TripResponseDto>> GetUserTripsAsync(int userId)
    {
        var trips = await _db.Trips
            .Include(t => t.Members)
                .ThenInclude(m => m.User)
            .Where(t => t.Members.Any(m => m.UserId == userId))
            .OrderByDescending(t => t.StartDate)
            .ToListAsync();

        return trips.Select(MapToDto).ToList();
    }

    public async Task<TripResponseDto> GetTripByIdAsync(int tripId, int userId)
    {
        var trip = await _db.Trips
            .Include(t => t.Members)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(t => t.Id == tripId)
            ?? throw new Exception("Trip not found.");

        if (!trip.Members.Any(m => m.UserId == userId))
            throw new Exception("Access denied.");

        return MapToDto(trip);
    }

    public async Task<TripResponseDto> UpdateTripAsync(int tripId, UpdateTripDto dto, int userId)
    {
        var trip = await _db.Trips
            .Include(t => t.Members)
                .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(t => t.Id == tripId)
            ?? throw new Exception("Trip not found.");

        var member = trip.Members.FirstOrDefault(m => m.UserId == userId)
            ?? throw new Exception("Access denied.");

        if (member.Role != TripRole.Admin)
            throw new Exception("Only admins can update the trip.");

        trip.Title = dto.Title;
        trip.Description = dto.Description;
        trip.Destination = dto.Destination;
        trip.StartDate = dto.StartDate;
        trip.EndDate = dto.EndDate;
        trip.CoverImageUrl = dto.CoverImageUrl;
        trip.Budget = dto.Budget;
        if (!string.IsNullOrWhiteSpace(dto.Currency)) trip.Currency = dto.Currency;

        await _db.SaveChangesAsync();
        return MapToDto(trip);
    }

    public async Task DeleteTripAsync(int tripId, int userId)
    {
        var trip = await _db.Trips
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.Id == tripId)
            ?? throw new Exception("Trip not found.");

        var member = trip.Members.FirstOrDefault(m => m.UserId == userId)
            ?? throw new Exception("Access denied.");

        if (member.Role != TripRole.Admin)
            throw new Exception("Only admins can delete the trip.");

        _db.Trips.Remove(trip);
        await _db.SaveChangesAsync();
    }

    public async Task AddMemberAsync(int tripId, string email, int requestingUserId)
    {
        var trip = await _db.Trips
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.Id == tripId)
            ?? throw new Exception("Trip not found.");

        var requester = trip.Members.FirstOrDefault(m => m.UserId == requestingUserId)
            ?? throw new Exception("Access denied.");

        if (requester.Role != TripRole.Admin)
            throw new Exception("Only admins can add members.");

        var userToAdd = await _db.Users.FirstOrDefaultAsync(u => u.Email == email)
            ?? throw new Exception("User not found.");

        if (trip.Members.Any(m => m.UserId == userToAdd.Id))
            throw new Exception("User is already a member.");

        _db.TripMembers.Add(new TripMember
        {
            TripId = tripId,
            UserId = userToAdd.Id,
            Role = TripRole.Member
        });

        await _db.SaveChangesAsync();
    }

    public async Task RemoveMemberAsync(int tripId, int memberUserId, int requestingUserId)
    {
        var trip = await _db.Trips
            .Include(t => t.Members)
            .FirstOrDefaultAsync(t => t.Id == tripId)
            ?? throw new Exception("Trip not found.");

        var requester = trip.Members.FirstOrDefault(m => m.UserId == requestingUserId)
            ?? throw new Exception("Access denied.");

        if (requester.Role != TripRole.Admin && requestingUserId != memberUserId)
            throw new Exception("Access denied.");

        var memberToRemove = trip.Members.FirstOrDefault(m => m.UserId == memberUserId)
            ?? throw new Exception("Member not found.");

        var hasUnsettledDebt = await _db.Expenses
            .Where(e => e.TripId == tripId)
            .AnyAsync(e =>
                (e.PaidByUserId != memberUserId && e.Splits.Any(s => s.UserId == memberUserId && !s.IsSettled)) ||
                (e.PaidByUserId == memberUserId && e.Splits.Any(s => s.UserId != memberUserId && !s.IsSettled)));

        if (hasUnsettledDebt)
            throw new Exception("This member has unsettled payments. Settle all debts before removing them from the trip.");

        _db.TripMembers.Remove(memberToRemove);
        await _db.SaveChangesAsync();
    }

    private static TripResponseDto MapToDto(Trip trip) => new(
        trip.Id,
        trip.Title,
        trip.Description,
        trip.Destination,
        trip.StartDate,
        trip.EndDate,
        trip.CoverImageUrl,
        trip.Budget,
        trip.Currency,
        trip.CreatedAt,
        trip.CreatedByUserId,
        trip.Members.Select(m => new TripMemberDto(
            m.UserId,
            m.User.Name,
            m.User.Email,
            m.User.AvatarUrl,
            m.Role.ToString()
        )).ToList()
    );
}