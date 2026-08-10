using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;
using TripSplit.Service.Interfaces;

namespace TripSplit.Api.Controllers;

[ApiController]
[Route("api/push")]
[Authorize]
public class PushController : ControllerBase
{
    private readonly IPushNotificationService _push;
    private readonly IConfiguration _config;

    public PushController(IPushNotificationService push, IConfiguration config)
    {
        _push = push;
        _config = config;
    }

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>The browser needs this to open the push subscription — public by
    /// design, it identifies the sender, it does not authorize anything.</summary>
    [HttpGet("vapid-public-key")]
    [AllowAnonymous]
    public IActionResult GetVapidPublicKey() =>
        Ok(new { key = _config["Push:VapidPublicKey"] ?? "" });

    [HttpPost("subscribe")]
    public async Task<IActionResult> Subscribe(PushSubscriptionDto dto)
    {
        try { await _push.SubscribeAsync(GetUserId(), dto); return Ok(); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost("unsubscribe")]
    public async Task<IActionResult> Unsubscribe([FromBody] UnsubscribeDto dto)
    {
        try { await _push.UnsubscribeAsync(GetUserId(), dto.Endpoint); return NoContent(); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }
}

public record UnsubscribeDto(string Endpoint);
