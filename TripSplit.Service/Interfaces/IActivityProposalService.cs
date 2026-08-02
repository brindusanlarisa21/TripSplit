using TripSplit.Service.DTOs;

namespace TripSplit.Service.Interfaces;

public interface IActivityProposalService
{
    Task<List<ProposalResponseDto>> GetProposalsAsync(int tripId, int userId);
    Task<ProposalResponseDto> CreateProposalAsync(int tripId, CreateProposalDto dto, int userId);
    Task<ProposalResponseDto> VoteAsync(int tripId, int proposalId, VoteProposalDto dto, int userId);
}
