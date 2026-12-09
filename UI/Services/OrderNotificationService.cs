namespace UI.Services;

using Microsoft.AspNetCore.SignalR.Client;
using UI.Services.Auth;

/// <summary>
/// Keeps a live SignalR connection to the API's "orders" hub and refreshes the
/// user's orders when the worker publishes a status change.
/// </summary>
public sealed class OrderNotificationService(
  IConfiguration configuration,
  JwtAuthenticationStateProvider authState,
  CartService cartService,
  ILogger<OrderNotificationService> logger) : IAsyncDisposable
{
  // Must match the message name the worker sends.
  private const string MessageName = "OrderStatusChanged";

  private HubConnection? connection;

  public async Task StartAsync()
  {
    if (connection is not null)
    {
      return;
    }

    // The hub derives the user's group from the token, so the client only has to present it.
    if (await authState.GetTokenAsync() is null)
    {
      return;
    }

    var hubUrl = $"{configuration["ApiBaseUrl"]!.TrimEnd('/')}/hubs/orders";
    connection = new HubConnectionBuilder()
      .WithUrl(hubUrl, options => options.AccessTokenProvider = authState.GetTokenAsync)
      .WithAutomaticReconnect()
      .Build();

    connection.On<OrderStatusNotification>(MessageName, async _ =>
    {
      await cartService.RefreshOrdersAsync();
    });

    try
    {
      await connection.StartAsync();
      await connection.InvokeAsync("Subscribe");
    }
    catch (Exception ex)
    {
      // No hub yet (before the SignalR step), or the API is unreachable:
      // the Orders page still works, it just has no live updates.
      logger.LogWarning("Live order updates are not available ({ErrorType}).", ex.GetType().Name);
      await connection.DisposeAsync();
      connection = null; // try again the next time the Orders page opens
    }
  }

  public async ValueTask DisposeAsync()
  {
    if (connection is not null)
    {
      await connection.DisposeAsync();
    }
  }

  private sealed record OrderStatusNotification(string OrderId, string Status);
}
