using Microsoft.EntityFrameworkCore;
using TripSplit.Common.Enums;
using TripSplit.Common.Models;
using TripSplit.Service.Data;
using TripSplit.Service.DTOs;
using TripSplit.Service.Interfaces;

namespace TripSplit.Service.Services;

public class ActivityProposalService : IActivityProposalService
{
    private readonly AppDbContext _db;

    public ActivityProposalService(AppDbContext db) => _db = db;

    public async Task<List<ProposalResponseDto>> GetProposalsAsync(int tripId, int userId)
    {
        await EnsureMemberAsync(tripId, userId);
        var totalMembers = await _db.TripMembers.CountAsync(m => m.TripId == tripId);

        var proposals = await _db.ActivityProposals
            .Include(p => p.ProposedBy)
            .Include(p => p.Votes).ThenInclude(v => v.User)
            .Where(p => p.TripId == tripId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return proposals.Select(p => MapToDto(p, totalMembers)).ToList();
    }

    public async Task<ProposalResponseDto> CreateProposalAsync(int tripId, CreateProposalDto dto, int userId)
    {
        await EnsureMemberAsync(tripId, userId);

        var proposal = new ActivityProposal
        {
            TripId = tripId,
            ProposedByUserId = userId,
            Title = dto.Title.Trim(),
            Description = dto.Description?.Trim(),
            Location = dto.Location?.Trim(),
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Category = dto.Category,
            Cost = dto.Cost,
        };

        _db.ActivityProposals.Add(proposal);
        await _db.SaveChangesAsync();

        await _db.Entry(proposal).Reference(p => p.ProposedBy).LoadAsync();

        var totalMembers = await _db.TripMembers.CountAsync(m => m.TripId == tripId);
        return MapToDto(proposal, totalMembers);
    }

    public async Task<ProposalResponseDto> VoteAsync(int tripId, int proposalId, VoteProposalDto dto, int userId)
    {
        await EnsureMemberAsync(tripId, userId);

        var proposal = await _db.ActivityProposals
            .Include(p => p.ProposedBy)
            .Include(p => p.Votes).ThenInclude(v => v.User)
            .FirstOrDefaultAsync(p => p.Id == proposalId && p.TripId == tripId)
            ?? throw new Exception("Proposal not found.");

        if (proposal.Status != ProposalStatus.Open)
            throw new Exception("Voting is closed for this proposal.");

        var existing = proposal.Votes.FirstOrDefault(v => v.UserId == userId);
        if (existing != null)
            existing.Approved = dto.Approved;
        else
            proposal.Votes.Add(new ProposalVote { ProposalId = proposalId, UserId = userId, Approved = dto.Approved });

        var totalMembers = await _db.TripMembers.CountAsync(m => m.TripId == tripId);
        var approvals = proposal.Votes.Count(v => v.Approved);
        var rejections = proposal.Votes.Count(v => !v.Approved);
        var threshold = totalMembers / 2.0;

        if (approvals > threshold)
        {
            proposal.Status = ProposalStatus.Approved;
            _db.Activities.Add(new Activity
            {
                TripId = tripId,
                CreatedByUserId = proposal.ProposedByUserId,
                Title = proposal.Title,
                Description = proposal.Description,
                Location = proposal.Location,
                StartTime = proposal.StartTime,
                EndTime = proposal.EndTime ?? proposal.StartTime.AddHours(1),
                Category = (ActivityCategory)proposal.Category,
                Cost = proposal.Cost,
            });
        }
        else if (rejections > threshold)
        {
            proposal.Status = ProposalStatus.Rejected;
        }

        await _db.SaveChangesAsync();

        // reload votes with user info after save
        await _db.Entry(proposal).Collection(p => p.Votes).Query().Include(v => v.User).LoadAsync();

        return MapToDto(proposal, totalMembers);
    }

    private static ProposalResponseDto MapToDto(ActivityProposal p, int totalMembers) =>
        new(
            p.Id, p.TripId, p.ProposedByUserId, p.ProposedBy.Name,
            p.Title, p.Description, p.Location,
            p.StartTime, p.EndTime, p.Category, p.Cost,
            p.Status.ToString(), p.CreatedAt,
            p.Votes.Select(v => new ProposalVoteDto(v.UserId, v.User.Name, v.Approved)).ToList(),
            totalMembers
        );

    private async Task EnsureMemberAsync(int tripId, int userId)
    {
        var isMember = await _db.TripMembers.AnyAsync(m => m.TripId == tripId && m.UserId == userId);
        if (!isMember) throw new Exception("Access denied.");
    }
}
