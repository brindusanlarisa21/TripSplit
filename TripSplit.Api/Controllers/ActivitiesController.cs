using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TripSplit.Service.DTOs;
using TripSplit.Service.Interfaces;

namespace TripSplit.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId}/activities")]
[Authorize]
public class ActivitiesController : ControllerBase
{
    private readonly IActivityService _activityService;

    public ActivitiesController(IActivityService activityService)
    {
        _activityService = activityService;
    }

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetActivities(int tripId)
    {
        try
        {
            var activities = await _activityService.GetTripActivitiesAsync(tripId, GetUserId());
            return Ok(activities);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> CreateActivity(int tripId, CreateActivityDto dto)
    {
        try
        {
            var activity = await _activityService.CreateActivityAsync(tripId, dto, GetUserId());
            return CreatedAtAction(nameof(GetActivities), new { tripId }, activity);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{activityId}")]
    public async Task<IActionResult> UpdateActivity(int tripId, int activityId, CreateActivityDto dto)
    {
        try
        {
            return Ok(await _activityService.UpdateActivityAsync(tripId, activityId, dto, GetUserId()));
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{activityId}")]
    public async Task<IActionResult> DeleteActivity(int tripId, int activityId)
    {
        try
        {
            await _activityService.DeleteActivityAsync(tripId, activityId, GetUserId());
            return NoContent();
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
