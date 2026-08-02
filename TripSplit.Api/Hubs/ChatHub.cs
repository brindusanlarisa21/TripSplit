using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TripSplit.Common.Models;
using TripSplit.Service.Data;

namespace TripSplit.Api.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly AppDbContext _db;

    public ChatHub(AppDbContext db) => _db = db;

    public async Task JoinTrip(int tripId)
    {
        var userId = GetUserId();
        var isMember = await _db.TripMembers.AnyAsync(m => m.TripId == tripId && m.UserId == userId);
        if (!isMember) throw new HubException("Access denied.");

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(tripId));
    }

    public async Task LeaveTrip(int tripId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(tripId));
    }

    public async Task SendMessage(int tripId, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        var userId = GetUserId();
        var isMember = await _db.TripMembers.AnyAsync(m => m.TripId == tripId && m.UserId == userId);
        if (!isMember) throw new HubException("Access denied.");

        var user = await _db.Users.FindAsync(userId)
            ?? throw new HubException("User not found.");

        var message = new Message
        {
            TripId = tripId,
            UserId = userId,
            Text = text.Trim(),
            SentAt = DateTime.UtcNow,
        };

        _db.Messages.Add(message);
        await _db.SaveChangesAsync();

        await Clients.Group(GroupName(tripId)).SendAsync("ReceiveMessage", new
        {
            id = message.Id,
            tripId = message.TripId,
            userId = message.UserId,
            userName = user.Name,
            text = message.Text,
            sentAt = message.SentAt,
        });
    }

    private int GetUserId() =>
        int.Parse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new HubException("Unauthorized."));

    private static string GroupName(int tripId) => $"trip-{tripId}";
}
