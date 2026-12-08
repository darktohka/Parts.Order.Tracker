using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using PartsOrderTracker.Worker.Models;
using PartsOrderTracker.Worker.Options;

namespace PartsOrderTracker.Worker.Services;

// Posts order status changes to the API, which broadcasts them to the UI through its SignalR hub.
public sealed class ApiOrderNotifier(
  HttpClient httpClient,
  IOptions<ApiOptions> options) : IOrderNotifier
{
  private const string NotifyPath = "internal/orders/notify";
  private const string ApiKeyHeader = "X-Internal-Api-Key";

  public async Task NotifyAsync(Order order, CancellationToken cancellationToken)
  {
    using var request = new HttpRequestMessage(HttpMethod.Post, NotifyPath)
    {
      Content = JsonContent.Create(new
      {
        userId = order.UserId,
        orderId = order.Id.ToString(),
        status = order.Status.ToString()
      })
    };
    request.Headers.Add(ApiKeyHeader, options.Value.NotifySecret);

    using var response = await httpClient.SendAsync(request, cancellationToken);
    response.EnsureSuccessStatusCode();
  }
}
