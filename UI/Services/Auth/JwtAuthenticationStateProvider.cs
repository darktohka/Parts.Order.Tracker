using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace UI.Services.Auth;

// Holds the JWT issued by PartsOrderTracker.Api in browser localStorage and exposes it as the
// Blazor authentication state. The token is only decoded for display; the API validates it.
public sealed class JwtAuthenticationStateProvider(IJSRuntime jsRuntime) : AuthenticationStateProvider
{
  public const string TokenStorageKey = "authToken";

  private static readonly AuthenticationState AnonymousState =
    new(new ClaimsPrincipal(new ClaimsIdentity()));

  private readonly SemaphoreSlim gate = new(1, 1);

  private AuthenticationState? cachedState;

  private string? token;

  public override async Task<AuthenticationState> GetAuthenticationStateAsync()
  {
    if (cachedState is not null)
    {
      return cachedState;
    }

    await gate.WaitAsync();
    try
    {
      return cachedState ??= await LoadAsync();
    }
    finally
    {
      gate.Release();
    }
  }

  // Used by the HTTP message handler and the SignalR connection.
  public async Task<string?> GetTokenAsync()
  {
    await GetAuthenticationStateAsync();
    return token;
  }

  public async Task SignInAsync(string jwt)
  {
    token = jwt;
    await jsRuntime.InvokeVoidAsync("localStorage.setItem", TokenStorageKey, jwt);

    cachedState = CreateState(jwt);
    NotifyAuthenticationStateChanged(Task.FromResult(cachedState));
  }

  public async Task SignOutAsync()
  {
    token = null;
    await jsRuntime.InvokeVoidAsync("localStorage.removeItem", TokenStorageKey);

    cachedState = AnonymousState;
    NotifyAuthenticationStateChanged(Task.FromResult(cachedState));
  }

  private async Task<AuthenticationState> LoadAsync()
  {
    string? stored;
    try
    {
      stored = await jsRuntime.InvokeAsync<string?>("localStorage.getItem", TokenStorageKey);
    }
    catch (InvalidOperationException)
    {
      // JavaScript interop is not available (e.g. during prerendering).
      return AnonymousState;
    }
    catch (JSException)
    {
      return AnonymousState;
    }

    var state = CreateState(stored);
    if (state.User.Identity?.IsAuthenticated == true)
    {
      token = stored;
      return state;
    }

    if (!string.IsNullOrEmpty(stored))
    {
      await jsRuntime.InvokeVoidAsync("localStorage.removeItem", TokenStorageKey);
    }

    return AnonymousState;
  }

  private static AuthenticationState CreateState(string? jwt)
  {
    if (!TryReadClaims(jwt, out var claims))
    {
      return AnonymousState;
    }

    var identity = new ClaimsIdentity(claims, authenticationType: "jwt");
    return new AuthenticationState(new ClaimsPrincipal(identity));
  }

  private static bool TryReadClaims(string? jwt, out List<Claim> claims)
  {
    claims = [];

    if (string.IsNullOrWhiteSpace(jwt))
    {
      return false;
    }

    var segments = jwt.Split('.');
    if (segments.Length != 3)
    {
      return false;
    }

    try
    {
      using var document = JsonDocument.Parse(DecodeBase64Url(segments[1]));
      var payload = document.RootElement;

      if (!payload.TryGetProperty("exp", out var expires)
          || !expires.TryGetInt64(out var expiresAtSeconds)
          || DateTimeOffset.FromUnixTimeSeconds(expiresAtSeconds) <= DateTimeOffset.UtcNow)
      {
        return false;
      }

      var subject = GetString(payload, "sub");
      var name = GetString(payload, "name") ?? GetString(payload, "unique_name") ?? subject;

      if (!string.IsNullOrEmpty(subject))
      {
        claims.Add(new Claim(ClaimTypes.NameIdentifier, subject));
      }

      if (!string.IsNullOrEmpty(name))
      {
        claims.Add(new Claim(ClaimTypes.Name, name));
        claims.Add(new Claim("name", name));
      }

      return true;
    }
    catch (JsonException)
    {
      return false;
    }
    catch (FormatException)
    {
      return false;
    }
  }

  private static string? GetString(JsonElement element, string propertyName) =>
    element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
      ? value.GetString()
      : null;

  private static byte[] DecodeBase64Url(string value)
  {
    var base64 = value.Replace('-', '+').Replace('_', '/');
    base64 = (base64.Length % 4) switch
    {
      2 => base64 + "==",
      3 => base64 + "=",
      _ => base64,
    };

    return Convert.FromBase64String(base64);
  }
}
