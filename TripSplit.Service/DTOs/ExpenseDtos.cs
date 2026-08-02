namespace TripSplit.Service.DTOs;

public record CreateExpenseDto(
    string Title,
    decimal Amount,
    string Category,
    int PaidByUserId,
    List<int> SplitAmong
);

public record SettleDebtDto(int FromUserId, int ToUserId);

public record UpdateExpenseDto(
    string? Title,
    decimal? Amount,
    string? Category,
    int? PaidByUserId,
    List<int>? SplitAmong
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
    DateTime CreatedAt
);

public record BalancesResponseDto(
    decimal Net,
    decimal YouOwe,
    decimal YouAreOwed,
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
