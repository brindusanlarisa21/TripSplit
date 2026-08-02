using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;
using TripSplit.Api.Hubs;
using TripSplit.Service.DTOs;
using TripSplit.Service.Interfaces;

namespace TripSplit.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId}/proposals")]
[Authorize]
public class ActivityProposalsController : ControllerBase
{
    private readonly IActivityProposalService _proposalService;
    private readonly IHubContext<ChatHub> _hub;

    public ActivityProposalsController(IActivityProposalService proposalService, IHubContext<ChatHub> hub)
    {
        _proposalService = proposalService;
        _hub = hub;
    }

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetProposals(int tripId)
    {
        try
        {
            return Ok(await _proposalService.GetProposalsAsync(tripId, GetUserId()));
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost]
    public async Task<IActionResult> CreateProposal(int tripId, CreateProposalDto dto)
    {
        try
        {
            var result = await _proposalService.CreateProposalAsync(tripId, dto, GetUserId());
            await _hub.Clients.Group($"trip-{tripId}").SendAsync("ProposalCreated", result);
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost("{proposalId}/vote")]
    public async Task<IActionResult> Vote(int tripId, int proposalId, VoteProposalDto dto)
    {
        try
        {
            var result = await _proposalService.VoteAsync(tripId, proposalId, dto, GetUserId());
            await _hub.Clients.Group($"trip-{tripId}").SendAsync("ProposalUpdated", result);
            return Ok(result);
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }
}
