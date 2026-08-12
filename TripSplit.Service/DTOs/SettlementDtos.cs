namespace TripSplit.Service.DTOs;

public record CreateSettlementDto(
    int FromUserId,
    int ToUserId,
    decimal Amount,
    string Method,   // "Cash" | "Card"
    string Currency
);

public record SettlementResponseDto(
    int Id,
    string Method,
    string Status,
    string? CheckoutUrl   // non-null only for Card payments — Stripe-hosted checkout page
);
