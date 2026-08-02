using TripSplit.Service.DTOs;

namespace TripSplit.Service.Interfaces;

public interface IExpenseService
{
    Task<List<ExpenseResponseDto>> GetExpensesAsync(int tripId, int userId);
    Task<BalancesResponseDto> GetBalancesAsync(int tripId, int userId);
    Task<ExpenseResponseDto> CreateExpenseAsync(int tripId, CreateExpenseDto dto, int userId);
    Task DeleteExpenseAsync(int tripId, int expenseId, int userId);
    Task SettleDebtAsync(int tripId, SettleDebtDto dto, int userId);
    Task<ExpenseResponseDto> UpdateExpenseAsync(int tripId, int expenseId, UpdateExpenseDto dto, int userId);
}
