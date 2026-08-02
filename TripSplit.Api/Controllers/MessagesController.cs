using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TripSplit.Service.Data;

namespace TripSplit.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId}/messages")]
[Authorize]
public class MessagesController : ControllerBase
{
    private readonly AppDbContext _db;

    public MessagesController(AppDbContext db) => _db = db;

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> GetMessages(int tripId, [FromQuery] int limit = 50)
    {
        var userId = GetUserId();
        var isMember = await _db.TripMembers.AnyAsync(m => m.TripId == tripId && m.UserId == userId);
        if (!isMember) return Forbid();

        var messages = await _db.Messages
            .Include(m => m.User)
            .Where(m => m.TripId == tripId)
            .OrderByDescending(m => m.SentAt)
            .Take(limit)
            .OrderBy(m => m.SentAt)
            .Select(m => new
            {
                id = m.Id,
                tripId = m.TripId,
                userId = m.UserId,
                userName = m.User.Name,
                text = m.Text,
                sentAt = m.SentAt,
            })
            .ToListAsync();

        return Ok(messages);
    }
}
