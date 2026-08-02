namespace TripSplit.Service.DTOs;

public record CreateProposalDto(
    string Title,
    string? Description,
    string? Location,
    DateTime StartTime,
    DateTime? EndTime,
    int Category,
    decimal? Cost
);

public record VoteProposalDto(bool Approved);

public record ProposalVoteDto(int UserId, string UserName, bool Approved);

public record ProposalResponseDto(
    int Id,
    int TripId,
    int ProposedByUserId,
    string ProposedByName,
    string Title,
    string? Description,
    string? Location,
    DateTime StartTime,
    DateTime? EndTime,
    int Category,
    decimal? Cost,
    string Status,
    DateTime CreatedAt,
    List<ProposalVoteDto> Votes,
    int TotalMembers
);
