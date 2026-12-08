using Microsoft.AspNetCore.SignalR;

namespace PartsOrderTracker.Api.Hubs;

// The endpoint the UI connects to (/hubs/orders). The hub runs inside this API.
public sealed class OrdersHub : Hub
{
  // Must match the message name the UI listens for.
  public const string OrderStatusChangedMessage = "OrderStatusChanged";

  // The UI calls Subscribe with its user id (oid) and joins the group the Worker's notifications target.
  public Task Subscribe(string userId) =>
    Groups.AddToGroupAsync(Context.ConnectionId, userId);
}
