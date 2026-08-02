using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using TripSplit.Service.Data;
using TripSplit.Service.DTOs;

namespace TripSplit.Api.Controllers;

[ApiController]
[Route("api/trips/{tripId}/ai")]
[Authorize]
public class AiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _config;

    public AiController(AppDbContext db, IHttpClientFactory httpClientFactory, IConfiguration config)
    {
        _db = db;
        _httpClientFactory = httpClientFactory;
        _config = config;
    }

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("chat")]
    public async Task<IActionResult> Chat(int tripId, AiChatRequestDto dto)
    {
        var userId = GetUserId();
        var isMember = await _db.TripMembers.AnyAsync(m => m.TripId == tripId && m.UserId == userId);
        if (!isMember) return Forbid();

        var trip = await _db.Trips.FindAsync(tripId);
        if (trip == null) return NotFound();

        var apiKey = _config["Anthropic:ApiKey"];
        if (string.IsNullOrEmpty(apiKey))
            return BadRequest(new { message = "Anthropic API key not configured." });

        var systemPrompt = $"""
            Ești un asistent de călătorie pentru TripSplit, o aplicație de planificat călătorii în grup.
            Grupul călătorește în: {trip.Destination}.
            Perioada: {trip.StartDate:dd MMM yyyy} - {trip.EndDate:dd MMM yyyy}.

            Când dai recomandări:
            - Oferă întotdeauna 3 opțiuni: 💚 Budget (low cost), 💛 Mid-range, 💎 Premium
            - Include prețuri aproximative per persoană
            - Menționează obiceiuri locale relevante și sfaturi practice
            - Fii concis și practic
            - Folosește emoji pentru lizibilitate
            - Răspunde în limba în care scrie utilizatorul (română sau engleză)

            Dacă sunt întrebări despre activități, restaurante, transport sau cazare — dă exemple concrete din {trip.Destination}.
            """;

        var messages = new List<object>();

        if (dto.History != null)
        {
            foreach (var h in dto.History)
                messages.Add(new { role = h.Role, content = h.Content });
        }

        messages.Add(new { role = "user", content = dto.Message });

        var requestBody = new
        {
            model = "claude-haiku-4-5-20251001",
            max_tokens = 1024,
            system = systemPrompt,
            messages,
        };

        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Add("x-api-key", apiKey);
        client.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");

        var json = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await client.PostAsync("https://api.anthropic.com/v1/messages", content);

        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync();
            return BadRequest(new { message = $"AI error: {err}" });
        }

        var responseJson = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(responseJson);
        var reply = doc.RootElement
            .GetProperty("content")[0]
            .GetProperty("text")
            .GetString() ?? "Nu am putut genera un răspuns.";

        return Ok(new AiChatResponseDto(reply));
    }
}
