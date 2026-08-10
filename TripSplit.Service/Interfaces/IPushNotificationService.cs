namespace TripSplit.Service.Interfaces;

public record PushSubscriptionDto(string Endpoint, string P256dh, string Auth);

/// <summary>Sends Web Push notifications and manages who is subscribed to them.</summary>
public interface IPushNotificationService
{
    Task SubscribeAsync(int userId, PushSubscriptionDto subscription);
    Task UnsubscribeAsync(int userId, string endpoint);

    /// <summary>
    /// Pushes to every subscription a user has (phone, laptop, both), silently
    /// dropping ones the push service reports as gone rather than failing the
    /// whole call over one stale browser.
    /// </summary>
    Task NotifyUserAsync(int userId, string title, string body, string? url = null);

    /// <summary>Same as <see cref="NotifyUserAsync"/> but for everyone in the list at once.</summary>
    Task NotifyUsersAsync(IEnumerable<int> userIds, string title, string body, string? url = null);
}
