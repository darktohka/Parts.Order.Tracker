using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using PartsOrderTracker.Api.Dtos;
using PartsOrderTracker.Api.Hubs;

namespace PartsOrderTracker.Api.Controllers;

// Called by the Worker rather than by users, so it authenticates with a shared secret
// (Internal:NotifySecret) instead of a user login token.
[ApiController]
[Route("internal/orders")]
[AllowAnonymous]
public sealed class InternalOrdersController(
  IHubContext<OrdersHub> hubContext,
  IConfiguration configuration) : ControllerBase
{
  public const string ApiKeyHeader = "X-Internal-Api-Key";

  [HttpPost("notify")]
  public async Task<IActionResult> Notify(
    [FromBody] OrderStatusNotification notification,
    CancellationToken cancellationToken)
  {
    var expected = configuration["Internal:NotifySecret"];
    var provided = Request.Headers[ApiKeyHeader].ToString();
    if (string.IsNullOrEmpty(expected) ||
        !string.Equals(expected, provided, StringComparison.Ordinal))
    {
      return Unauthorized();
    }

    await hubContext.Clients
      .Group(notification.UserId)
      .SendAsync(OrdersHub.OrderStatusChangedMessage, notification, cancellationToken);

    return Accepted();
  }
}
