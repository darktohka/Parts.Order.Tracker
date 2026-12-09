using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace UI.Services.Auth;

public sealed record AuthResponse(string Token, DateTime ExpiresAtUtc, string UserId, string UserName);

public sealed record AuthResult(bool Succeeded, string? Error)
{
  public static AuthResult Success { get; } = new(true, null);

  public static AuthResult Failure(string error) => new(false, error);
}

// Talks to /api/auth and stores the returned token in the authentication state.
public sealed class AuthService(
  IHttpClientFactory httpClientFactory,
  JwtAuthenticationStateProvider authState)
{
  private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

  public Task<AuthResult> LoginAsync(string username, string password, CancellationToken cancellationToken = default) =>
    SendAsync("api/auth/login", username, password, cancellationToken);

  public Task<AuthResult> RegisterAsync(string username, string password, CancellationToken cancellationToken = default) =>
    SendAsync("api/auth/register", username, password, cancellationToken);

  private async Task<AuthResult> SendAsync(
    string path, string username, string password, CancellationToken cancellationToken)
  {
    try
    {
      var client = httpClientFactory.CreateClient("AuthApi");
      using var response = await client.PostAsJsonAsync(
        path, new { username, password }, JsonOptions, cancellationToken);

      if (!response.IsSuccessStatusCode)
      {
        return AuthResult.Failure(await ReadErrorAsync(response));
      }

      var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions, cancellationToken);
      if (auth is null || string.IsNullOrEmpty(auth.Token))
      {
        return AuthResult.Failure("The server returned an empty response. Please try again.");
      }

      await authState.SignInAsync(auth.Token);
      return AuthResult.Success;
    }
    catch (HttpRequestException)
    {
      return AuthResult.Failure("The server could not be reached. Please try again.");
    }
    catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
      return AuthResult.Failure("The server took too long to respond. Please try again.");
    }
  }

  private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
  {
    try
    {
      using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
      if (document.RootElement.TryGetProperty("detail", out var detail)
          && detail.GetString() is { Length: > 0 } detailText)
      {
        return detailText;
      }

      if (document.RootElement.TryGetProperty("title", out var title)
          && title.GetString() is { Length: > 0 } titleText)
      {
        return titleText;
      }
    }
    catch (JsonException)
    {
    }

    return response.StatusCode switch
    {
      HttpStatusCode.Unauthorized => "Invalid username or password.",
      HttpStatusCode.Conflict => "That username is already taken.",
      _ => "The request failed. Please try again.",
    };
  }
}
