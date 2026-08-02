using TripSplit.Common.Enums;

namespace TripSplit.Common.Models;

public class ActivityProposal
{
    public int Id { get; set; }
    public int TripId { get; set; }
    public int ProposedByUserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Location { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int Category { get; set; }
    public decimal? Cost { get; set; }
    public ProposalStatus Status { get; set; } = ProposalStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Trip Trip { get; set; } = null!;
    public User ProposedBy { get; set; } = null!;
    public ICollection<ProposalVote> Votes { get; set; } = new List<ProposalVote>();
}

public class ProposalVote
{
    public int Id { get; set; }
    public int ProposalId { get; set; }
    public int UserId { get; set; }
    public bool Approved { get; set; }

    public ActivityProposal Proposal { get; set; } = null!;
    public User User { get; set; } = null!;
}
