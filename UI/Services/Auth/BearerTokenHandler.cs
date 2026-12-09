using System.Net.Http.Headers;

namespace UI.Services.Auth;

// Adds the stored JWT to every request sent through the "PartsApi" HttpClient.
public sealed class BearerTokenHandler(JwtAuthenticationStateProvider authState) : DelegatingHandler
{
  protected override async Task<HttpResponseMessage> SendAsync(
    HttpRequestMessage request, CancellationToken cancellationToken)
  {
    if (request.Headers.Authorization is null)
    {
      var token = await authState.GetTokenAsync();
      if (!string.IsNullOrEmpty(token))
      {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
      }
    }

    return await base.SendAsync(request, cancellationToken);
  }
}
