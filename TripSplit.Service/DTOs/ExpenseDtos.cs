namespace TripSplit.Service.DTOs;

public record CreateExpenseDto(
    string Title,
    decimal Amount,
    string Category,
    int PaidByUserId,
    List<int> SplitAmong,
    string? Currency = null
);

public record SettleDebtDto(int FromUserId, int ToUserId, string Currency);

public record UpdateExpenseDto(
    string? Title,
    decimal? Amount,
    string? Category,
    int? PaidByUserId,
    List<int>? SplitAmong,
    string? Currency
);

public record ExpenseResponseDto(
    int Id,
    string Title,
    decimal Amount,
    string Category,
    int PaidByUserId,
    string PaidByName,
    decimal YourShare,   // for payer: sum others owe you; for others: your own share
    bool YouPaid,
    bool Settled,
    string Currency,
    int SplitCount,
    List<int> SplitAmong,
    DateTime CreatedAt
);

/// <summary>Nothing converts between currencies, so "how much net" only means
/// something within one currency at a time — a trip that mixes EUR and RON
/// gets one of these per currency rather than one number that quietly adds
/// them together.</summary>
public record CurrencyBalanceDto(
    string Currency,
    decimal Net,
    decimal YouOwe,
    decimal YouAreOwed
);

public record BalancesResponseDto(
    List<CurrencyBalanceDto> ByCurrency,
    List<DebtDto> Debts
);

public record DebtDto(
    int FromUserId,
    string FromName,
    int ToUserId,
    string ToName,
    decimal Amount,
    string Currency,
    bool Settled,
    string? ToPaymentLink
);
