using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TripSplit.Service.DTOs;
using TripSplit.Service.Interfaces;

namespace TripSplit.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId}")]
[Authorize]
public class GroupController : ControllerBase
{
    private readonly IGroupService _groupService;

    public GroupController(IGroupService groupService)
    {
        _groupService = groupService;
    }

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // ---- invite ----

    [HttpGet("invite")]
    public async Task<IActionResult> GetInvite(int tripId)
    {
        try { return Ok(await _groupService.GetActiveInviteAsync(tripId, GetUserId())); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost("invite")]
    public async Task<IActionResult> CreateInvite(int tripId)
    {
        try { return Ok(await _groupService.CreateInviteAsync(tripId, GetUserId())); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    // ---- checklist ----

    [HttpGet("checklist")]
    public async Task<IActionResult> GetChecklist(int tripId)
    {
        try { return Ok(await _groupService.GetChecklistAsync(tripId, GetUserId())); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost("checklist")]
    public async Task<IActionResult> AddChecklistItem(int tripId, CreateChecklistItemDto dto)
    {
        try { return Ok(await _groupService.AddChecklistItemAsync(tripId, dto, GetUserId())); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPut("checklist/{itemId}")]
    public async Task<IActionResult> UpdateChecklistItem(int tripId, int itemId, UpdateChecklistItemDto dto)
    {
        try { return Ok(await _groupService.UpdateChecklistItemAsync(tripId, itemId, dto, GetUserId())); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpDelete("checklist/{itemId}")]
    public async Task<IActionResult> DeleteChecklistItem(int tripId, int itemId)
    {
        try { await _groupService.DeleteChecklistItemAsync(tripId, itemId, GetUserId()); return NoContent(); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    // ---- documents ----

    [HttpGet("documents")]
    public async Task<IActionResult> GetDocuments(int tripId)
    {
        try { return Ok(await _groupService.GetDocumentsAsync(tripId, GetUserId())); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost("documents")]
    public async Task<IActionResult> AddDocument(int tripId, CreateDocumentDto dto)
    {
        try { return Ok(await _groupService.AddDocumentAsync(tripId, dto, GetUserId())); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    /// <summary>Ten megabytes covers a boarding pass or a booking PDF; anything
    /// larger is almost certainly a mistake on a 46 GB disk.</summary>
    private const long MaxUploadBytes = 10 * 1024 * 1024;

    [HttpPost("documents/upload")]
    [RequestSizeLimit(MaxUploadBytes)]
    public async Task<IActionResult> UploadDocument(
        int tripId,
        IFormFile file,
        [FromForm] string? title,
        [FromForm] string? kind,
        [FromForm] string? note,
        [FromForm] int? activityId,
        [FromForm] int? ownerUserId,
        [FromForm] DateTime? expiresAt)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new { message = "Niciun fișier primit." });

        if (file.Length > MaxUploadBytes)
            return BadRequest(new { message = "Fișierul depășește 10 MB." });

        try
        {
            await using var stream = file.OpenReadStream();
            var dto = new CreateDocumentDto(
                title ?? string.Empty, kind ?? "other", note, null, expiresAt, ownerUserId, activityId);

            return Ok(await _groupService.UploadDocumentAsync(
                tripId, dto, stream, file.FileName, file.ContentType, file.Length, GetUserId()));
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpGet("documents/{documentId}/file")]
    public async Task<IActionResult> DownloadDocument(int tripId, int documentId)
    {
        try
        {
            var (content, fileName, contentType) =
                await _groupService.OpenDocumentFileAsync(tripId, documentId, GetUserId());

            // inline so a PDF opens in the browser rather than downloading.
            Response.Headers.ContentDisposition = $"inline; filename=\"{Uri.EscapeDataString(fileName)}\"";
            return File(content, contentType);
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPut("documents/{documentId}")]
    public async Task<IActionResult> UpdateDocument(int tripId, int documentId, CreateDocumentDto dto)
    {
        try { return Ok(await _groupService.UpdateDocumentAsync(tripId, documentId, dto, GetUserId())); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpDelete("documents/{documentId}")]
    public async Task<IActionResult> DeleteDocument(int tripId, int documentId)
    {
        try { await _groupService.DeleteDocumentAsync(tripId, documentId, GetUserId()); return NoContent(); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }
}

[ApiController]
[Route("api/invite")]
public class InviteController : ControllerBase
{
    private readonly IGroupService _groupService;

    public InviteController(IGroupService groupService)
    {
        _groupService = groupService;
    }

    /// <summary>Public preview so someone can see what they are joining before signing in.</summary>
    [HttpGet("{token}")]
    [AllowAnonymous]
    public async Task<IActionResult> Preview(string token)
    {
        try { return Ok(await _groupService.PreviewInviteAsync(token)); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost("{token}/join")]
    [Authorize]
    public async Task<IActionResult> Join(string token)
    {
        try
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var tripId = await _groupService.JoinByTokenAsync(token, userId);
            return Ok(new { tripId });
        }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }
}
