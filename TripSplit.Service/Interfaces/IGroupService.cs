using TripSplit.Service.DTOs;

namespace TripSplit.Service.Interfaces;

public interface IGroupService
{
    // Invites
    Task<InviteResponseDto> CreateInviteAsync(int tripId, int userId);
    Task<InviteResponseDto?> GetActiveInviteAsync(int tripId, int userId);
    Task<InvitePreviewDto> PreviewInviteAsync(string token);
    Task<int> JoinByTokenAsync(string token, int userId);

    // Checklist
    Task<List<ChecklistItemDto>> GetChecklistAsync(int tripId, int userId);
    Task<ChecklistItemDto> AddChecklistItemAsync(int tripId, CreateChecklistItemDto dto, int userId);
    Task<ChecklistItemDto> UpdateChecklistItemAsync(int tripId, int itemId, UpdateChecklistItemDto dto, int userId);
    Task DeleteChecklistItemAsync(int tripId, int itemId, int userId);

    // Documents
    Task<List<DocumentDto>> GetDocumentsAsync(int tripId, int userId);
    Task<DocumentDto> AddDocumentAsync(int tripId, CreateDocumentDto dto, int userId);
    Task<DocumentDto> UpdateDocumentAsync(int tripId, int documentId, CreateDocumentDto dto, int userId);

    /// <summary>Creates a document from an uploaded file.</summary>
    Task<DocumentDto> UploadDocumentAsync(
        int tripId, CreateDocumentDto dto, Stream content, string fileName,
        string? contentType, long size, int userId);

    /// <summary>The stream plus what the browser needs to name and type it.</summary>
    Task<(Stream Content, string FileName, string ContentType)> OpenDocumentFileAsync(
        int tripId, int documentId, int userId);
    Task DeleteDocumentAsync(int tripId, int documentId, int userId);
}
