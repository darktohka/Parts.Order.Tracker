namespace UI.Services.Auth;

// Keeps post-login redirects on this site: only relative paths are accepted.
public static class SafeReturnUrl
{
  public static string? Of(string? returnUrl)
  {
    if (string.IsNullOrWhiteSpace(returnUrl))
    {
      return null;
    }

    if (returnUrl.StartsWith("//", StringComparison.Ordinal)
        || returnUrl.StartsWith("/\\", StringComparison.Ordinal)
        || returnUrl.Contains("://", StringComparison.Ordinal)
        || returnUrl.Contains(':')
        || returnUrl.Contains('\\'))
    {
      return null;
    }

    return returnUrl.TrimStart('/');
  }
}
