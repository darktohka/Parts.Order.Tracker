namespace PartsOrderTracker.Api.Options;

// Self-hosted authentication settings. Tokens are signed by this API with a shared key,
// so no external identity provider is needed.
public sealed class AuthOptions
{
  public const string SectionName = "Auth";

  // Minimum length for the HS256 signing key, in bytes.
  public const int MinimumSigningKeyBytes = 32;

  public string Issuer { get; set; } = "parts-order-tracker";

  public string Audience { get; set; } = "parts-order-tracker-ui";

  // HS256 key. Must be at least 32 bytes; supply it through configuration, never in source control.
  public string SigningKey { get; set; } = string.Empty;

  public int TokenLifetimeHours { get; set; } = 8;
}
