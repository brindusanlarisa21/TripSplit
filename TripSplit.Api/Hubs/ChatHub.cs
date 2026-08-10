using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TripSplit.Common.Models;
using TripSplit.Service.Data;
using TripSplit.Service.Interfaces;

namespace TripSplit.Api.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly AppDbContext _db;
    private readonly IPushNotificationService _push;
    private readonly TripPresenceTracker _presence;

    public ChatHub(AppDbContext db, IPushNotificationService push, TripPresenceTracker presence)
    {
        _db = db;
        _push = push;
        _presence = presence;
    }

    public async Task JoinTrip(int tripId)
    {
        var userId = GetUserId();
        var isMember = await _db.TripMembers.AnyAsync(m => m.TripId == tripId && m.UserId == userId);
        if (!isMember) throw new HubException("Access denied.");

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(tripId));
        _presence.Join(Context.ConnectionId, tripId, userId);
    }

    public async Task LeaveTrip(int tripId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(tripId));
        _presence.Leave(Context.ConnectionId, tripId, GetUserId());
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _presence.Disconnected(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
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

        // Awaited rather than fired-and-forgotten: _db is scoped to this hub
        // invocation and would be disposed out from under a detached task.
        var memberIds = await _db.TripMembers
            .Where(m => m.TripId == tripId && m.UserId != userId)
            .Select(m => m.UserId)
            .ToListAsync();
        memberIds = memberIds.Where(id => !_presence.IsPresent(tripId, id)).ToList();
        if (memberIds.Count > 0)
        {
            await _push.NotifyUsersAsync(memberIds, user.Name, message.Text, $"/trips/{tripId}?tab=chat");
        }
    }

    private int GetUserId() =>
        int.Parse(Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new HubException("Unauthorized."));

    private static string GroupName(int tripId) => $"trip-{tripId}";
}
