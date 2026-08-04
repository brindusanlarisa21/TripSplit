using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using TripSplit.Common.Models;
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

    /// <summary>The caller's own assistant thread for this trip, oldest first.</summary>
    [HttpGet("messages")]
    public async Task<IActionResult> GetMessages(int tripId)
    {
        var userId = GetUserId();
        var isMember = await _db.TripMembers.AnyAsync(m => m.TripId == tripId && m.UserId == userId);
        if (!isMember) return Forbid();

        var messages = await _db.AiMessages
            .Where(m => m.TripId == tripId && m.UserId == userId)
            .OrderBy(m => m.CreatedAt).ThenBy(m => m.Id)
            .Select(m => new AiHistoryMessageDto(m.Id, m.Role, m.Content, m.CreatedAt))
            .ToListAsync();

        return Ok(messages);
    }

    [HttpDelete("messages")]
    public async Task<IActionResult> ClearMessages(int tripId)
    {
        var userId = GetUserId();
        var isMember = await _db.TripMembers.AnyAsync(m => m.TripId == tripId && m.UserId == userId);
        if (!isMember) return Forbid();

        var messages = _db.AiMessages.Where(m => m.TripId == tripId && m.UserId == userId);
        _db.AiMessages.RemoveRange(messages);
        await _db.SaveChangesAsync();
        return NoContent();
    }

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

        var memberCount = await _db.TripMembers.CountAsync(m => m.TripId == tripId);
        var spent = await _db.Expenses.Where(e => e.TripId == tripId).SumAsync(e => (decimal?)e.Amount) ?? 0m;
        var budgetLine = trip.Budget is > 0
            ? $"Buget total: {trip.Budget:0} {trip.Currency}. Cheltuit până acum: {spent:0} {trip.Currency}. Rămas: {trip.Budget - spent:0} {trip.Currency}."
            : "Grupul nu a setat un buget.";

        // $$ so the literal JSON braces in the plan template stay literal.
        var systemPrompt = $$"""
            Ești un asistent de călătorie pentru TripSplit, o aplicație de planificat călătorii în grup.
            Grupul călătorește în: {{trip.Destination}}.
            Perioada: {{trip.StartDate:yyyy-MM-dd}} - {{trip.EndDate:yyyy-MM-dd}}.
            Sunt {{memberCount}} persoane. {{budgetLine}}

            Când dai recomandări:
            - Oferă întotdeauna 3 opțiuni: 💚 Budget (low cost), 💛 Mid-range, 💎 Premium
            - Include prețuri aproximative per persoană
            - Menționează obiceiuri locale relevante și sfaturi practice
            - Fii concis și practic
            - Folosește emoji pentru lizibilitate
            - Răspunde în limba în care scrie utilizatorul (română sau engleză)

            Dacă sunt întrebări despre activități, restaurante, transport sau cazare — dă exemple concrete din {{trip.Destination}}.

            FOARTE IMPORTANT — plan adăugabil:
            Ori de câte ori răspunsul tău ar conține un program pe o zi sau o listă de activități,
            folosește unealta `propune_plan` în loc să scrii programul în text.
            Interfața transformă rezultatul uneltei în carduri pe care utilizatorul le poate
            adăuga direct în itinerar sau trimite la vot în chat.

            În textul scris lasă doar contextul și sfaturile — nu repeta orele, activitățile
            și prețurile pe care le-ai trimis prin unealtă, și nu menționa unealta.
            Nu folosi unealta dacă întrebarea nu cere un program (de exemplu la întrebări
            despre obiceiuri locale sau despre vreme).
            """;

        // A tool with a schema is far more reliable than asking for JSON in prose.
        var planTool = new
        {
            name = "propune_plan",
            description =
                "Propune programul unei zile în 3 variante de buget. " +
                "Fiecare variantă are propriul program, cu locuri și prețuri diferite — " +
                "nu aceleași activități cu alt cost.",
            input_schema = new
            {
                type = "object",
                properties = new
                {
                    day = new
                    {
                        type = "string",
                        description = $"Ziua propusă, format YYYY-MM-DD, între {trip.StartDate:yyyy-MM-dd} și {trip.EndDate:yyyy-MM-dd}.",
                    },
                    tiers = new
                    {
                        type = "array",
                        minItems = 3,
                        maxItems = 3,
                        description = "Exact 3 variante: economic, mediu, premium.",
                        items = new
                        {
                            type = "object",
                            properties = new
                            {
                                level = new { type = "string", @enum = new[] { "economic", "mediu", "premium" } },
                                amount = new { type = "number", description = $"Cost total pe persoană, în {trip.Currency}." },
                                summary = new { type = "string", description = "O singură propoziție cu ce include varianta." },
                                items = new
                                {
                                    type = "array",
                                    minItems = 1,
                                    description = "Programul complet al zilei pentru această variantă.",
                                    items = new
                                    {
                                        type = "object",
                                        properties = new
                                        {
                                            time = new { type = "string", description = "Ora de început, format HH:mm." },
                                            title = new { type = "string" },
                                            location = new { type = "string", description = "Adresa sau zona; omite dacă nu se aplică." },
                                            category = new { type = "string", @enum = new[] { "sight", "food", "stay", "travel", "fun", "transit" } },
                                            cost = new { type = "number", description = $"Cost pe persoană în {trip.Currency}; omite dacă e gratuit." },
                                            durationMin = new { type = "integer", description = "Durata în minute; omite dacă nu se știe." },
                                        },
                                        required = new[] { "time", "title", "category" },
                                    },
                                },
                            },
                            required = new[] { "level", "amount", "summary", "items" },
                        },
                    },
                },
                required = new[] { "day", "tiers" },
            },
        };

        // History comes from the stored thread, not the client, so it survives reloads.
        var stored = await _db.AiMessages
            .Where(m => m.TripId == tripId && m.UserId == userId)
            .OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .Take(30)
            .ToListAsync();
        stored.Reverse();

        var messages = stored
            .Select(m => (object)new { role = m.Role, content = m.Content })
            .ToList();

        messages.Add(new { role = "user", content = dto.Message });

        var requestBody = new
        {
            model = "claude-haiku-4-5-20251001",
            // Three full schedules in one reply — a tight cap truncates the plan.
            max_tokens = 4096,
            system = systemPrompt,
            messages,
            tools = new[] { planTool },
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

        // The reply is a list of blocks: prose plus, when a schedule was proposed,
        // a tool_use block holding it. Flatten both into one stored message.
        var prose = new StringBuilder();
        string? planJson = null;

        foreach (var block in doc.RootElement.GetProperty("content").EnumerateArray())
        {
            var type = block.GetProperty("type").GetString();

            if (type == "text" && block.TryGetProperty("text", out var textEl))
            {
                var chunk = textEl.GetString();
                if (!string.IsNullOrWhiteSpace(chunk))
                {
                    if (prose.Length > 0) prose.Append("\n\n");
                    prose.Append(chunk.Trim());
                }
            }
            else if (type == "tool_use"
                && block.TryGetProperty("name", out var nameEl)
                && nameEl.GetString() == "propune_plan"
                && block.TryGetProperty("input", out var inputEl))
            {
                planJson = inputEl.GetRawText();
            }
        }

        // A tool call often comes with little or no prose — that is not a failure.
        var reply = prose.Length > 0
            ? prose.ToString()
            : planJson is not null
                ? "Ți-am pregătit ziua în trei variante de buget:"
                : "Nu am putut genera un răspuns.";

        // Kept as a fenced block so the stored thread and the live reply parse identically.
        if (planJson is not null)
            reply += $"\n\n```plan\n{planJson}\n```";

        var now = DateTime.UtcNow;
        _db.AiMessages.Add(new AiMessage { TripId = tripId, UserId = userId, Role = "user", Content = dto.Message, CreatedAt = now });
        _db.AiMessages.Add(new AiMessage { TripId = tripId, UserId = userId, Role = "assistant", Content = reply, CreatedAt = now.AddMilliseconds(1) });
        await _db.SaveChangesAsync();

        return Ok(new AiChatResponseDto(reply));
    }
}
