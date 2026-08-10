using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TripSplit.Common.Enums;
using TripSplit.Common.Models;
using TripSplit.Service.Data;
using TripSplit.Service.DTOs;
using TripSplit.Service.Interfaces;

namespace TripSplit.Service.Services;

public class GroupService : IGroupService
{
    private readonly AppDbContext _db;
    private readonly IDocumentStorage _storage;
    private readonly IPushNotificationService _push;
    private readonly string _frontendBaseUrl;

    // Ambiguous characters (0/O, 1/I/L) are left out so codes can be read out loud.
    private const string CodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int InviteDays = 14;

    public GroupService(AppDbContext db, IConfiguration config, IDocumentStorage storage, IPushNotificationService push)
    {
        _db = db;
        _storage = storage;
        _push = push;
        _frontendBaseUrl = config["Frontend:BaseUrl"]?.TrimEnd('/') ?? "http://localhost:5173";
    }

    /// <summary>Pushes to every trip member except the one who triggered the
    /// event — they already know, they just did it.</summary>
    private async Task NotifyOthersAsync(int tripId, int actingUserId, string body, string url)
    {
        var trip = await _db.Trips.FindAsync(tripId);
        var memberIds = await _db.TripMembers
            .Where(m => m.TripId == tripId && m.UserId != actingUserId)
            .Select(m => m.UserId)
            .ToListAsync();

        if (memberIds.Count > 0)
            await _push.NotifyUsersAsync(memberIds, trip?.Title ?? "TripSplit", body, url);
    }

    // ---------------- helpers ----------------

    private async Task<TripMember> RequireMemberAsync(int tripId, int userId) =>
        await _db.TripMembers.FirstOrDefaultAsync(m => m.TripId == tripId && m.UserId == userId)
            ?? throw new Exception("Access denied.");

    private async Task RequireAdminAsync(int tripId, int userId)
    {
        var member = await RequireMemberAsync(tripId, userId);
        if (member.Role != TripRole.Admin)
            throw new Exception("Only admins can do this.");
    }

    private static string NewCode()
    {
        var bytes = RandomNumberGenerator.GetBytes(8);
        return new string(bytes.Select(b => CodeAlphabet[b % CodeAlphabet.Length]).ToArray());
    }

    private InviteResponseDto MapInvite(TripInvite invite) => new(
        invite.Token,
        $"{_frontendBaseUrl}/invite/{invite.Token}",
        $"{invite.Token[..4]}-{invite.Token[4..]}",
        invite.ExpiresAt
    );

    // ---------------- invites ----------------

    public async Task<InviteResponseDto?> GetActiveInviteAsync(int tripId, int userId)
    {
        await RequireMemberAsync(tripId, userId);

        var invite = await _db.TripInvites
            .Where(i => i.TripId == tripId && !i.Revoked && i.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(i => i.CreatedAt)
            .FirstOrDefaultAsync();

        return invite is null ? null : MapInvite(invite);
    }

    public async Task<InviteResponseDto> CreateInviteAsync(int tripId, int userId)
    {
        await RequireAdminAsync(tripId, userId);

        // Reuse a still-valid link so the code stays stable between visits.
        var existing = await GetActiveInviteAsync(tripId, userId);
        if (existing is not null) return existing;

        string token;
        do { token = NewCode(); }
        while (await _db.TripInvites.AnyAsync(i => i.Token == token));

        var invite = new TripInvite
        {
            TripId = tripId,
            Token = token,
            CreatedByUserId = userId,
            ExpiresAt = DateTime.UtcNow.AddDays(InviteDays)
        };

        _db.TripInvites.Add(invite);
        await _db.SaveChangesAsync();

        return MapInvite(invite);
    }

    private async Task<TripInvite> ResolveInviteAsync(string token)
    {
        var normalized = token.Replace("-", "").Replace(" ", "").ToUpperInvariant();

        var invite = await _db.TripInvites
            .Include(i => i.Trip).ThenInclude(t => t.Members)
            .Include(i => i.CreatedBy)
            .FirstOrDefaultAsync(i => i.Token == normalized)
            ?? throw new Exception("Invitation not found.");

        if (invite.Revoked) throw new Exception("This invitation was revoked.");
        if (invite.ExpiresAt <= DateTime.UtcNow) throw new Exception("This invitation has expired.");

        return invite;
    }

    public async Task<InvitePreviewDto> PreviewInviteAsync(string token)
    {
        var invite = await ResolveInviteAsync(token);
        var trip = invite.Trip;

        return new InvitePreviewDto(
            trip.Id, trip.Title, trip.Destination,
            trip.StartDate, trip.EndDate,
            trip.Members.Count,
            invite.CreatedBy.Name
        );
    }

    public async Task<int> JoinByTokenAsync(string token, int userId)
    {
        var invite = await ResolveInviteAsync(token);

        if (invite.Trip.Members.Any(m => m.UserId == userId))
            return invite.TripId;

        _db.TripMembers.Add(new TripMember
        {
            TripId = invite.TripId,
            UserId = userId,
            Role = TripRole.Member
        });

        await _db.SaveChangesAsync();
        return invite.TripId;
    }

    // ---------------- checklist ----------------

    private static ChecklistItemDto MapChecklistItem(ChecklistItem c) => new(
        c.Id, c.Text, c.Done, c.AssignedUserId, c.AssignedUser?.Name, c.SortOrder
    );

    public async Task<List<ChecklistItemDto>> GetChecklistAsync(int tripId, int userId)
    {
        await RequireMemberAsync(tripId, userId);

        var items = await _db.ChecklistItems
            .Include(c => c.AssignedUser)
            .Where(c => c.TripId == tripId)
            .OrderBy(c => c.Done).ThenBy(c => c.SortOrder).ThenBy(c => c.Id)
            .ToListAsync();

        return items.Select(MapChecklistItem).ToList();
    }

    public async Task<ChecklistItemDto> AddChecklistItemAsync(int tripId, CreateChecklistItemDto dto, int userId)
    {
        await RequireMemberAsync(tripId, userId);

        if (string.IsNullOrWhiteSpace(dto.Text))
            throw new Exception("Text is required.");

        var maxOrder = await _db.ChecklistItems
            .Where(c => c.TripId == tripId)
            .Select(c => (int?)c.SortOrder)
            .MaxAsync() ?? 0;

        var item = new ChecklistItem
        {
            TripId = tripId,
            Text = dto.Text.Trim(),
            AssignedUserId = dto.AssignedUserId,
            SortOrder = maxOrder + 1,
            CreatedByUserId = userId
        };

        _db.ChecklistItems.Add(item);
        await _db.SaveChangesAsync();
        await _db.Entry(item).Reference(c => c.AssignedUser).LoadAsync();

        return MapChecklistItem(item);
    }

    public async Task<ChecklistItemDto> UpdateChecklistItemAsync(int tripId, int itemId, UpdateChecklistItemDto dto, int userId)
    {
        await RequireMemberAsync(tripId, userId);

        var item = await _db.ChecklistItems
            .Include(c => c.AssignedUser)
            .FirstOrDefaultAsync(c => c.Id == itemId && c.TripId == tripId)
            ?? throw new Exception("Checklist item not found.");

        if (dto.Text is not null) item.Text = dto.Text.Trim();
        if (dto.Done.HasValue) item.Done = dto.Done.Value;
        if (dto.Unassign == true) item.AssignedUserId = null;
        else if (dto.AssignedUserId.HasValue) item.AssignedUserId = dto.AssignedUserId.Value;

        await _db.SaveChangesAsync();
        await _db.Entry(item).Reference(c => c.AssignedUser).LoadAsync();

        return MapChecklistItem(item);
    }

    public async Task DeleteChecklistItemAsync(int tripId, int itemId, int userId)
    {
        await RequireMemberAsync(tripId, userId);

        var item = await _db.ChecklistItems
            .FirstOrDefaultAsync(c => c.Id == itemId && c.TripId == tripId)
            ?? throw new Exception("Checklist item not found.");

        _db.ChecklistItems.Remove(item);
        await _db.SaveChangesAsync();
    }

    // ---------------- documents ----------------

    private static DocumentDto MapDocument(TripDocument d) => new(
        d.Id, d.Title, d.Kind, d.Note, d.FileUrl, d.ExpiresAt,
        d.OwnerUserId, d.OwnerUser?.Name,
        d.ExpiresAt.HasValue && d.ExpiresAt.Value <= DateTime.UtcNow.AddMonths(6),
        d.CreatedAt,
        d.ActivityId, d.Activity?.Title,
        d.OriginalFileName, d.SizeBytes
    );

    public async Task<List<DocumentDto>> GetDocumentsAsync(int tripId, int userId)
    {
        await RequireMemberAsync(tripId, userId);

        var docs = await _db.TripDocuments
            .Include(d => d.OwnerUser)
            .Include(d => d.Activity)
            .Where(d => d.TripId == tripId)
            .OrderBy(d => d.CreatedAt)
            .ToListAsync();

        return docs.Select(MapDocument).ToList();
    }

    /// <summary>An activity may only be attached to if it belongs to this trip.</summary>
    private async Task<int?> ValidateActivityAsync(int tripId, int? activityId)
    {
        if (activityId is null) return null;

        var exists = await _db.Activities.AnyAsync(a => a.Id == activityId && a.TripId == tripId);
        if (!exists) throw new Exception("Activity not found in this trip.");

        return activityId;
    }

    public async Task<DocumentDto> UploadDocumentAsync(
        int tripId, CreateDocumentDto dto, Stream content, string fileName,
        string? contentType, long size, int userId)
    {
        await RequireMemberAsync(tripId, userId);

        var title = string.IsNullOrWhiteSpace(dto.Title) ? Path.GetFileNameWithoutExtension(fileName) : dto.Title.Trim();
        if (string.IsNullOrWhiteSpace(title)) throw new Exception("Title is required.");

        var stored = await _storage.SaveAsync(tripId, content, fileName);

        var doc = new TripDocument
        {
            TripId = tripId,
            Title = title,
            Kind = string.IsNullOrWhiteSpace(dto.Kind) ? "other" : dto.Kind,
            Note = dto.Note,
            ExpiresAt = dto.ExpiresAt,
            OwnerUserId = dto.OwnerUserId,
            ActivityId = await ValidateActivityAsync(tripId, dto.ActivityId),
            StoredFileName = stored,
            OriginalFileName = fileName,
            ContentType = contentType,
            SizeBytes = size,
            UploadedByUserId = userId,
        };

        _db.TripDocuments.Add(doc);
        await _db.SaveChangesAsync();
        await _db.Entry(doc).Reference(d => d.OwnerUser).LoadAsync();
        await _db.Entry(doc).Reference(d => d.Activity).LoadAsync();

        await NotifyOthersAsync(tripId, userId, body: $"Document nou: {title}", url: $"/trips/{tripId}?tab=members");

        return MapDocument(doc);
    }

    public async Task<(Stream Content, string FileName, string ContentType)> OpenDocumentFileAsync(
        int tripId, int documentId, int userId)
    {
        await RequireMemberAsync(tripId, userId);

        var doc = await _db.TripDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId && d.TripId == tripId)
            ?? throw new Exception("Document not found.");

        if (string.IsNullOrWhiteSpace(doc.StoredFileName))
            throw new Exception("This document has no uploaded file.");

        return (
            _storage.OpenRead(tripId, doc.StoredFileName),
            doc.OriginalFileName ?? doc.Title,
            doc.ContentType ?? "application/octet-stream"
        );
    }

    public async Task<DocumentDto> AddDocumentAsync(int tripId, CreateDocumentDto dto, int userId)
    {
        await RequireMemberAsync(tripId, userId);

        if (string.IsNullOrWhiteSpace(dto.Title))
            throw new Exception("Title is required.");

        var doc = new TripDocument
        {
            TripId = tripId,
            Title = dto.Title.Trim(),
            Kind = string.IsNullOrWhiteSpace(dto.Kind) ? "other" : dto.Kind,
            Note = dto.Note,
            FileUrl = dto.FileUrl,
            ExpiresAt = dto.ExpiresAt,
            OwnerUserId = dto.OwnerUserId,
            ActivityId = await ValidateActivityAsync(tripId, dto.ActivityId),
            UploadedByUserId = userId
        };

        _db.TripDocuments.Add(doc);
        await _db.SaveChangesAsync();
        await _db.Entry(doc).Reference(d => d.OwnerUser).LoadAsync();
        await _db.Entry(doc).Reference(d => d.Activity).LoadAsync();

        await NotifyOthersAsync(tripId, userId, body: $"Document nou: {doc.Title}", url: $"/trips/{tripId}?tab=members");

        return MapDocument(doc);
    }

    public async Task<DocumentDto> UpdateDocumentAsync(int tripId, int documentId, CreateDocumentDto dto, int userId)
    {
        await RequireMemberAsync(tripId, userId);

        if (string.IsNullOrWhiteSpace(dto.Title))
            throw new Exception("Title is required.");

        var doc = await _db.TripDocuments
            .Include(d => d.OwnerUser)
            .FirstOrDefaultAsync(d => d.Id == documentId && d.TripId == tripId)
            ?? throw new Exception("Document not found.");

        doc.Title = dto.Title.Trim();
        doc.Kind = string.IsNullOrWhiteSpace(dto.Kind) ? "other" : dto.Kind;
        doc.Note = dto.Note;
        // An uploaded file keeps its own URL — editing the details must not
        // detach the file, and the edit form does not offer to replace it.
        if (doc.StoredFileName is null)
            doc.FileUrl = dto.FileUrl;
        doc.ExpiresAt = dto.ExpiresAt;
        doc.OwnerUserId = dto.OwnerUserId;
        doc.ActivityId = await ValidateActivityAsync(tripId, dto.ActivityId);

        await _db.SaveChangesAsync();
        await _db.Entry(doc).Reference(d => d.OwnerUser).LoadAsync();
        await _db.Entry(doc).Reference(d => d.Activity).LoadAsync();

        return MapDocument(doc);
    }

    public async Task DeleteDocumentAsync(int tripId, int documentId, int userId)
    {
        await RequireMemberAsync(tripId, userId);

        var doc = await _db.TripDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId && d.TripId == tripId)
            ?? throw new Exception("Document not found.");

        // Drop the file too, otherwise the disk fills with orphans.
        if (!string.IsNullOrWhiteSpace(doc.StoredFileName))
            _storage.Delete(tripId, doc.StoredFileName);

        _db.TripDocuments.Remove(doc);
        await _db.SaveChangesAsync();
    }
}
