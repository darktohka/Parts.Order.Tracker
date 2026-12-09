using System.Security.Claims;

namespace PartsOrderTracker.Api.Services;

// The logged-in user, read from the validated JWT issued by AuthController.
public sealed class ClaimsCurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
  // "sub" carries the Mongo user id; JwtBearer maps it to NameIdentifier.
  public string UserId =>
    httpContextAccessor.HttpContext?.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
    ?? httpContextAccessor.HttpContext?.User.FindFirst("sub")?.Value
    ?? throw new InvalidOperationException("No logged-in user with a subject (sub) claim.");

  public string UserName =>
    httpContextAccessor.HttpContext?.User.FindFirst("name")?.Value
    ?? httpContextAccessor.HttpContext?.User.Identity?.Name
    ?? string.Empty;

  // Accounts are username/password only, so there is no email claim.
  public string Email => string.Empty;
}
