using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PartsOrderTracker.Api.Models;
using PartsOrderTracker.Api.Services;

namespace PartsOrderTracker.Api.Controllers;

// Username/password endpoints for the self-hosted account store.
[ApiController]
[Route("api/auth")]
public sealed class AuthController(UserService userService, TokenService tokenService) : ControllerBase
{
  public sealed record CredentialsRequest(string Username, string Password);

  public sealed record AuthResponse(string Token, DateTime ExpiresAtUtc, string UserId, string UserName);

  [HttpPost("register")]
  [AllowAnonymous]
  [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
  [ProducesResponseType(StatusCodes.Status400BadRequest)]
  [ProducesResponseType(StatusCodes.Status409Conflict)]
  public async Task<ActionResult<AuthResponse>> Register(
    CredentialsRequest request, CancellationToken cancellationToken)
  {
    var result = await userService.RegisterAsync(request.Username, request.Password, cancellationToken);
    if (result.User is null)
    {
      var statusCode = result.UsernameTaken
        ? StatusCodes.Status409Conflict
        : StatusCodes.Status400BadRequest;

      return StatusCode(statusCode, Problem(detail: result.Error, statusCode: statusCode));
    }

    return StatusCode(StatusCodes.Status201Created, ToResponse(result.User));
  }

  [HttpPost("login")]
  [AllowAnonymous]
  [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
  [ProducesResponseType(StatusCodes.Status401Unauthorized)]
  public async Task<ActionResult<AuthResponse>> Login(
    CredentialsRequest request, CancellationToken cancellationToken)
  {
    var user = await userService.ValidateCredentialsAsync(
      request.Username, request.Password, cancellationToken);

    if (user is null)
    {
      return Unauthorized(Problem(detail: "Invalid username or password.", statusCode: StatusCodes.Status401Unauthorized));
    }

    return Ok(ToResponse(user));
  }

  private AuthResponse ToResponse(User user)
  {
    var issued = tokenService.Issue(user);
    return new AuthResponse(issued.Token, issued.ExpiresAtUtc, user.Id.ToString(), user.Username);
  }

  private ProblemDetails Problem(string? detail, int statusCode) => new()
  {
    Status = statusCode,
    Title = statusCode == StatusCodes.Status401Unauthorized ? "Sign in failed" : "Registration failed",
    Detail = detail,
  };
}
