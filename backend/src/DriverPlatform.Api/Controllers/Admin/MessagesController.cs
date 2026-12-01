using DriverPlatform.Application.Auth;
using DriverPlatform.Application.Messages;
using DriverPlatform.Application.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DriverPlatform.Api.Controllers.Admin;

/// <summary>Admin → Messages: what went out to drivers and clients, and sending it again.</summary>
[ApiController]
[Route("api/admin/messages")]
[Authorize(Policy = Policies.Staff)]
public sealed class MessagesController(IMessageLogService messages) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<MessageList>> List([FromQuery] MessageQuery query, CancellationToken cancellationToken) =>
        Ok(await messages.ListAsync(query, cancellationToken));

    [HttpGet("{id:long}")]
    public async Task<ActionResult<MessageDetail>> Detail(long id, CancellationToken cancellationToken) =>
        Ok(await messages.DetailAsync(id, cancellationToken));

    [HttpPost("{id:long}/resend")]
    public async Task<IActionResult> Resend(long id, CancellationToken cancellationToken)
    {
        await messages.ResendAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>The message written out for the office's own WhatsApp (wa.me), until the Business account is connected.</summary>
    [HttpGet("{id:long}/whatsapp")]
    public async Task<ActionResult<ShiftWhatsAppMessage>> WhatsApp(long id, CancellationToken cancellationToken) =>
        Ok(await messages.WhatsAppAsync(id, cancellationToken));
}
