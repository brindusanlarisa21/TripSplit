namespace TripSplit.Service.Interfaces;

/// <summary>Where uploaded files live. Kept behind an interface so the disk can
/// be swapped for object storage without touching the service.</summary>
public interface IDocumentStorage
{
    /// <returns>The generated name to record on the document.</returns>
    Task<string> SaveAsync(int tripId, Stream content, string originalFileName, CancellationToken ct = default);

    Stream OpenRead(int tripId, string storedFileName);

    void Delete(int tripId, string storedFileName);
}
