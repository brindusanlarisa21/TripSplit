using Microsoft.Extensions.Configuration;
using TripSplit.Service.Interfaces;

namespace TripSplit.Service.Services;

/// <summary>
/// Files on disk, under a directory per trip. The name on disk is generated —
/// the uploaded name is only kept in the database — so a crafted filename
/// cannot traverse out of the directory or collide with an existing file.
/// </summary>
public class FileDocumentStorage : IDocumentStorage
{
    private readonly string _root;

    public FileDocumentStorage(IConfiguration config)
    {
        _root = config["Storage:DocumentsPath"] ?? "/app/documents";
        Directory.CreateDirectory(_root);
    }

    private string TripDirectory(int tripId)
    {
        var path = Path.Combine(_root, tripId.ToString());
        Directory.CreateDirectory(path);
        return path;
    }

    public async Task<string> SaveAsync(int tripId, Stream content, string originalFileName, CancellationToken ct = default)
    {
        // Only the extension survives from the caller, and only if it looks sane.
        var extension = Path.GetExtension(originalFileName);
        if (extension.Length > 10 || extension.Any(c => !char.IsLetterOrDigit(c) && c != '.'))
            extension = string.Empty;

        var stored = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";

        await using var file = File.Create(Path.Combine(TripDirectory(tripId), stored));
        await content.CopyToAsync(file, ct);

        return stored;
    }

    public Stream OpenRead(int tripId, string storedFileName)
        => File.OpenRead(ResolveWithinTrip(tripId, storedFileName));

    public void Delete(int tripId, string storedFileName)
    {
        var path = ResolveWithinTrip(tripId, storedFileName);
        if (File.Exists(path)) File.Delete(path);
    }

    /// <summary>Guards against a stored name that somehow points elsewhere.</summary>
    private string ResolveWithinTrip(int tripId, string storedFileName)
    {
        var directory = Path.GetFullPath(TripDirectory(tripId));
        var full = Path.GetFullPath(Path.Combine(directory, storedFileName));

        if (!full.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("Refusing to read outside the trip's directory.");

        return full;
    }
}
