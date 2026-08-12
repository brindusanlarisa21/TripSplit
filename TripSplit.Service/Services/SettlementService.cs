using Microsoft.EntityFrameworkCore;
using TripSplit.Common.Enums;
using TripSplit.Common.Models;
using TripSplit.Service.Data;
using TripSplit.Service.DTOs;
using TripSplit.Service.Interfaces;

namespace TripSplit.Service.Services;

public class SettlementService : ISettlementService
{
    private readonly AppDbContext _db;

    public SettlementService(AppDbContext db) => _db = db;

    public async Task<SettlementResponseDto> CreateSettlementAsync(int tripId, CreateSettlementDto dto, int userId)
    {
        var isMember = await _db.TripMembers.AnyAsync(m => m.TripId == tripId && m.UserId == userId);
        if (!isMember) throw new Exception("Access denied.");

        if (userId != dto.FromUserId && userId != dto.ToUserId)
            throw new Exception("You can only create settlements involving yourself.");

        var settlement = new Settlement
        {
            TripId = tripId,
            FromUserId = dto.FromUserId,
            ToUserId = dto.ToUserId,
            Amount = dto.Amount,
            Method = SettlementMethod.Cash,
            Status = SettlementStatus.Completed,
        };

        await MarkSplitsSettledAsync(tripId, dto.FromUserId, dto.ToUserId, dto.Currency);

        _db.Settlements.Add(settlement);
        await _db.SaveChangesAsync();

        return new SettlementResponseDto(settlement.Id, "Cash", "Completed", null);
    }

    public Task HandleStripeWebhookAsync(string payload, string signature) => Task.CompletedTask;

    private async Task MarkSplitsSettledAsync(int tripId, int fromUserId, int toUserId, string currency)
    {
        // Scoped to one currency — settling the EUR debt between two people
        // must not also mark a separate RON debt between them as paid.
        var splits = await _db.ExpenseSplits
            .Include(s => s.Expense)
            .Where(s =>
                s.Expense.TripId == tripId &&
                s.UserId == fromUserId &&
                s.Expense.PaidByUserId == toUserId &&
                s.Expense.Currency == currency &&
                !s.IsSettled)
            .ToListAsync();

        foreach (var split in splits)
            split.IsSettled = true;
    }
}
