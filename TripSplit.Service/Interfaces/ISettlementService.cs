using TripSplit.Service.DTOs;

namespace TripSplit.Service.Interfaces;

public interface ISettlementService
{
    Task<SettlementResponseDto> CreateSettlementAsync(int tripId, CreateSettlementDto dto, int userId);
    Task HandleStripeWebhookAsync(string payload, string signature);
}
