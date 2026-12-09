using Microsoft.AspNetCore.SignalR;

namespace PartsOrderTracker.Api.Hubs;

// The endpoint the UI connects to (/hubs/orders). The hub runs inside this API and requires
// a valid JWT, so the group comes from the token's user id and cannot be chosen by the client.
public sealed class OrdersHub : Hub
{
  // Must match the message name the UI listens for.
  public const string OrderStatusChangedMessage = "OrderStatusChanged";

  // The UI subscribes to live order updates for the signed-in user.
  public Task Subscribe()
  {
    var userId = Context.UserIdentifier;
    return string.IsNullOrEmpty(userId)
      ? Task.CompletedTask
      : Groups.AddToGroupAsync(Context.ConnectionId, userId);
  }
}
