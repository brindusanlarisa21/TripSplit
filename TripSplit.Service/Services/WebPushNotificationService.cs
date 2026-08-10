using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TripSplit.Common.Models;
using TripSplit.Service.Data;
using TripSplit.Service.Interfaces;
using WebPush;

namespace TripSplit.Service.Services;

public class WebPushNotificationService : IPushNotificationService
{
    private readonly AppDbContext _db;
    private readonly ILogger<WebPushNotificationService> _logger;
    private readonly VapidDetails? _vapid;

    public WebPushNotificationService(AppDbContext db, IConfiguration config, ILogger<WebPushNotificationService> logger)
    {
        _db = db;
        _logger = logger;

        var publicKey = config["Push:VapidPublicKey"];
        var privateKey = config["Push:VapidPrivateKey"];
        var subject = config["Push:VapidSubject"] ?? "mailto:support@tripsplit.abrdns.com";

        // No keys configured (e.g. a fresh local checkout) means push is a
        // no-op rather than a crash — the same pattern as the email sender.
        _vapid = string.IsNullOrWhiteSpace(publicKey) || string.IsNullOrWhiteSpace(privateKey)
            ? null
            : new VapidDetails(subject, publicKey, privateKey);
    }

    public async Task SubscribeAsync(int userId, PushSubscriptionDto subscription)
    {
        var existing = await _db.PushSubscriptions.FirstOrDefaultAsync(s => s.Endpoint == subscription.Endpoint);
        if (existing != null)
        {
            // Same browser resubscribing (e.g. after a key rotation) — keep
            // one row per endpoint and just repoint it at the current user.
            existing.UserId = userId;
            existing.P256dh = subscription.P256dh;
            existing.Auth = subscription.Auth;
        }
        else
        {
            _db.PushSubscriptions.Add(new Common.Models.PushSubscription
            {
                UserId = userId,
                Endpoint = subscription.Endpoint,
                P256dh = subscription.P256dh,
                Auth = subscription.Auth,
            });
        }
        await _db.SaveChangesAsync();
    }

    public async Task UnsubscribeAsync(int userId, string endpoint)
    {
        var sub = await _db.PushSubscriptions.FirstOrDefaultAsync(s => s.UserId == userId && s.Endpoint == endpoint);
        if (sub is null) return;
        _db.PushSubscriptions.Remove(sub);
        await _db.SaveChangesAsync();
    }

    public async Task NotifyUserAsync(int userId, string title, string body, string? url = null) =>
        await NotifyUsersAsync([userId], title, body, url);

    public async Task NotifyUsersAsync(IEnumerable<int> userIds, string title, string body, string? url = null)
    {
        if (_vapid is null) return;

        var ids = userIds.Distinct().ToList();
        var subs = await _db.PushSubscriptions.Where(s => ids.Contains(s.UserId)).ToListAsync();
        if (subs.Count == 0) return;

        var payload = JsonSerializer.Serialize(new { title, body, url });
        var client = new WebPushClient();

        foreach (var sub in subs)
        {
            try
            {
                await client.SendNotificationAsync(
                    new WebPush.PushSubscription(sub.Endpoint, sub.P256dh, sub.Auth), payload, _vapid);
            }
            catch (WebPushException ex) when (ex.StatusCode is System.Net.HttpStatusCode.NotFound or System.Net.HttpStatusCode.Gone)
            {
                // The browser dropped this subscription (uninstalled, permission
                // revoked, storage cleared) — stop trying to reach it.
                _db.PushSubscriptions.Remove(sub);
            }
            catch (WebPushException ex)
            {
                _logger.LogWarning(ex, "Push notification failed for subscription {Id}.", sub.Id);
            }
        }

        await _db.SaveChangesAsync();
    }
}
