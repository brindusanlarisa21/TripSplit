using Microsoft.EntityFrameworkCore;
using TripSplit.Common.Enums;
using TripSplit.Common.Models;
using TripSplit.Service.Data;
using TripSplit.Service.DTOs;
using TripSplit.Service.Interfaces;

namespace TripSplit.Service.Services;

public class ExpenseService : IExpenseService
{
    private readonly AppDbContext _db;

    public ExpenseService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<ExpenseResponseDto>> GetExpensesAsync(int tripId, int userId)
    {
        await EnsureMemberAsync(tripId, userId);

        var currency = await GetTripCurrencyAsync(tripId);
        var expenses = await _db.Expenses
            .Include(e => e.PaidBy)
            .Include(e => e.Splits)
            .Where(e => e.TripId == tripId)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();

        return expenses.Select(e => MapToDto(e, userId, currency)).ToList();
    }

    public async Task<BalancesResponseDto> GetBalancesAsync(int tripId, int userId)
    {
        await EnsureMemberAsync(tripId, userId);

        var currency = await GetTripCurrencyAsync(tripId);
        var expenses = await _db.Expenses
            .Include(e => e.PaidBy)
            .Include(e => e.Splits)
                .ThenInclude(s => s.User)
            .Where(e => e.TripId == tripId)
            .ToListAsync();

        var members = await _db.TripMembers
            .Include(m => m.User)
            .Where(m => m.TripId == tripId)
            .ToDictionaryAsync(m => m.UserId, m => m.User);

        // Build raw debt: (debtor, creditor) -> amount owed
        var rawDebt = new Dictionary<(int debtor, int creditor), decimal>();

        foreach (var expense in expenses)
        {
            foreach (var split in expense.Splits.Where(s => s.UserId != expense.PaidByUserId && !s.IsSettled))
            {
                var key = (split.UserId, expense.PaidByUserId);
                rawDebt.TryGetValue(key, out var existing);
                rawDebt[key] = existing + split.Amount;
            }
        }

        // Simplify each pair: net out mutual debts
        var allPairs = rawDebt.Keys
            .Select(k => k.debtor < k.creditor ? (k.debtor, k.creditor) : (k.creditor, k.debtor))
            .Distinct()
            .ToList();

        var debts = new List<DebtDto>();

        foreach (var (a, b) in allPairs)
        {
            rawDebt.TryGetValue((a, b), out var aOwesB);
            rawDebt.TryGetValue((b, a), out var bOwesA);
            var net = aOwesB - bOwesA;

            if (net > 0.005m && members.ContainsKey(a) && members.ContainsKey(b))
                debts.Add(new DebtDto(a, members[a].Name, b, members[b].Name, Math.Round(net, 2), currency, false, members[b].PaymentLink));
            else if (net < -0.005m && members.ContainsKey(a) && members.ContainsKey(b))
                debts.Add(new DebtDto(b, members[b].Name, a, members[a].Name, Math.Round(-net, 2), currency, false, members[a].PaymentLink));
        }

        var youOwe = debts.Where(d => d.FromUserId == userId).Sum(d => d.Amount);
        var youAreOwed = debts.Where(d => d.ToUserId == userId).Sum(d => d.Amount);
        var netBalance = youAreOwed - youOwe;

        return new BalancesResponseDto(Math.Round(netBalance, 2), youOwe, youAreOwed, debts);
    }

    public async Task<ExpenseResponseDto> CreateExpenseAsync(int tripId, CreateExpenseDto dto, int userId)
    {
        await EnsureMemberAsync(tripId, userId);

        var currency = await GetTripCurrencyAsync(tripId);

        if (!Enum.TryParse<ExpenseCategory>(dto.Category, true, out var category))
            throw new Exception("Invalid category.");

        if (dto.Amount <= 0)
            throw new Exception("Amount must be greater than zero.");

        var splitUserIds = dto.SplitAmong.Distinct().ToList();
        if (splitUserIds.Count == 0)
            throw new Exception("At least one person must be in the split.");

        var splitAmount = Math.Round(dto.Amount / splitUserIds.Count, 2);

        var expense = new Expense
        {
            TripId = tripId,
            Title = dto.Title,
            Amount = dto.Amount,
            Category = category,
            PaidByUserId = dto.PaidByUserId,
            Splits = splitUserIds.Select(uid => new ExpenseSplit
            {
                UserId = uid,
                Amount = splitAmount,
            }).ToList(),
        };

        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync();

        await _db.Entry(expense).Reference(e => e.PaidBy).LoadAsync();
        await _db.Entry(expense).Collection(e => e.Splits).LoadAsync();

        return MapToDto(expense, userId, currency);
    }

    public async Task DeleteExpenseAsync(int tripId, int expenseId, int userId)
    {
        await EnsureMemberAsync(tripId, userId);

        var expense = await _db.Expenses
            .FirstOrDefaultAsync(e => e.Id == expenseId && e.TripId == tripId)
            ?? throw new Exception("Expense not found.");

        if (expense.PaidByUserId != userId)
        {
            var member = await _db.TripMembers
                .FirstOrDefaultAsync(m => m.TripId == tripId && m.UserId == userId)
                ?? throw new Exception("Access denied.");

            if (member.Role != TripRole.Admin)
                throw new Exception("Only the payer or a trip admin can delete this expense.");
        }

        _db.Expenses.Remove(expense);
        await _db.SaveChangesAsync();
    }

    public async Task SettleDebtAsync(int tripId, SettleDebtDto dto, int userId)
    {
        await EnsureMemberAsync(tripId, userId);

        if (userId != dto.FromUserId && userId != dto.ToUserId)
            throw new Exception("You can only settle debts that involve yourself.");

        var splits = await _db.ExpenseSplits
            .Include(s => s.Expense)
            .Where(s =>
                s.Expense.TripId == tripId &&
                s.UserId == dto.FromUserId &&
                s.Expense.PaidByUserId == dto.ToUserId &&
                !s.IsSettled)
            .ToListAsync();

        foreach (var split in splits)
            split.IsSettled = true;

        await _db.SaveChangesAsync();
    }

    public async Task<ExpenseResponseDto> UpdateExpenseAsync(int tripId, int expenseId, UpdateExpenseDto dto, int userId)
    {
        await EnsureMemberAsync(tripId, userId);

        var currency = await GetTripCurrencyAsync(tripId);
        var expense = await _db.Expenses
            .Include(e => e.PaidBy)
            .Include(e => e.Splits)
            .FirstOrDefaultAsync(e => e.Id == expenseId && e.TripId == tripId)
            ?? throw new Exception("Expense not found.");

        // Only the current payer or an admin can edit
        if (expense.PaidByUserId != userId)
        {
            var member = await _db.TripMembers
                .FirstOrDefaultAsync(m => m.TripId == tripId && m.UserId == userId)
                ?? throw new Exception("Access denied.");
            if (member.Role != TripRole.Admin)
                throw new Exception("Only the payer or a trip admin can edit this expense.");
        }

        if (dto.Title != null) expense.Title = dto.Title;
        if (dto.Amount.HasValue)
        {
            if (dto.Amount.Value <= 0) throw new Exception("Amount must be greater than zero.");
            expense.Amount = dto.Amount.Value;
        }
        if (dto.Category != null)
        {
            if (!Enum.TryParse<ExpenseCategory>(dto.Category, true, out var category))
                throw new Exception("Invalid category.");
            expense.Category = category;
        }
        if (dto.PaidByUserId.HasValue) expense.PaidByUserId = dto.PaidByUserId.Value;

        if (dto.SplitAmong != null)
        {
            var splitUserIds = dto.SplitAmong.Distinct().ToList();
            if (splitUserIds.Count == 0) throw new Exception("At least one person must be in the split.");

            var splitAmount = Math.Round(expense.Amount / splitUserIds.Count, 2);

            _db.ExpenseSplits.RemoveRange(expense.Splits);
            expense.Splits = splitUserIds.Select(uid => new ExpenseSplit
            {
                UserId = uid,
                Amount = splitAmount,
            }).ToList();
        }
        else if (dto.Amount.HasValue)
        {
            // Re-calculate split amounts if amount changed but split list didn't
            var splitAmount = Math.Round(expense.Amount / expense.Splits.Count, 2);
            foreach (var s in expense.Splits) s.Amount = splitAmount;
        }

        await _db.SaveChangesAsync();

        await _db.Entry(expense).Reference(e => e.PaidBy).LoadAsync();

        return MapToDto(expense, userId, currency);
    }

    private async Task EnsureMemberAsync(int tripId, int userId)
    {
        var isMember = await _db.TripMembers.AnyAsync(m => m.TripId == tripId && m.UserId == userId);
        if (!isMember)
            throw new Exception("Access denied.");
    }

    /// <summary>All expenses in a trip are summed together with no currency
    /// conversion, so they share the trip's own currency rather than each
    /// carrying one of their own.</summary>
    private async Task<string> GetTripCurrencyAsync(int tripId)
    {
        var currency = await _db.Trips.Where(t => t.Id == tripId).Select(t => t.Currency).FirstOrDefaultAsync();
        return string.IsNullOrWhiteSpace(currency) ? "EUR" : currency;
    }

    private static ExpenseResponseDto MapToDto(Expense e, int userId, string currency)
    {
        var userSplit = e.Splits.FirstOrDefault(s => s.UserId == userId);
        var youPaid = e.PaidByUserId == userId;

        bool settled;
        decimal yourShare;

        if (youPaid)
        {
            // What others owe you = sum of all non-payer splits
            var otherSplits = e.Splits.Where(s => s.UserId != userId).ToList();
            yourShare = otherSplits.Sum(s => s.Amount);
            settled = otherSplits.Count == 0 || otherSplits.All(s => s.IsSettled);
        }
        else
        {
            yourShare = userSplit?.Amount ?? 0;
            settled = userSplit?.IsSettled ?? false;
        }

        return new ExpenseResponseDto(
            e.Id,
            e.Title,
            e.Amount,
            e.Category.ToString().ToLower(),
            e.PaidByUserId,
            e.PaidBy?.Name ?? string.Empty,
            yourShare,
            youPaid,
            settled,
            currency,
            e.Splits.Count,
            e.CreatedAt
        );
    }
}
