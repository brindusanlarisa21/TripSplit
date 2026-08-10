using System.Collections.Concurrent;

namespace TripSplit.Api.Hubs;

/// <summary>
/// Who currently has a trip's chat open, across every connection (tabs,
/// devices). A push notification is only useful to someone who is not
/// already looking at the message as it arrives live.
/// </summary>
public class TripPresenceTracker
{
    private readonly ConcurrentDictionary<int, ConcurrentDictionary<int, byte>> _byTrip = new();
    // A dropped connection (closed tab, lost network) never calls LeaveTrip,
    // so cleanup on disconnect needs to know what that connection had joined.
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<(int TripId, int UserId), byte>> _byConnection = new();

    public void Join(string connectionId, int tripId, int userId)
    {
        _byTrip.GetOrAdd(tripId, _ => new ConcurrentDictionary<int, byte>())[userId] = 0;
        _byConnection.GetOrAdd(connectionId, _ => new ConcurrentDictionary<(int, int), byte>())[(tripId, userId)] = 0;
    }

    public void Leave(string connectionId, int tripId, int userId)
    {
        if (_byTrip.TryGetValue(tripId, out var users)) users.TryRemove(userId, out _);
        if (_byConnection.TryGetValue(connectionId, out var joined)) joined.TryRemove((tripId, userId), out _);
    }

    public void Disconnected(string connectionId)
    {
        if (!_byConnection.TryRemove(connectionId, out var joined)) return;
        foreach (var (tripId, userId) in joined.Keys)
        {
            if (_byTrip.TryGetValue(tripId, out var users)) users.TryRemove(userId, out _);
        }
    }

    public bool IsPresent(int tripId, int userId) =>
        _byTrip.TryGetValue(tripId, out var users) && users.ContainsKey(userId);
}
