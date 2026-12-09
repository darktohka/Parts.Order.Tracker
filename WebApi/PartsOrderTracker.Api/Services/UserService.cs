using System.Text.RegularExpressions;
using MongoDB.Driver;
using PartsOrderTracker.Api.Models;

namespace PartsOrderTracker.Api.Services;

public sealed record RegistrationResult(User? User, string? Error, bool UsernameTaken = false);

// Owns the "users" collection: registration, credential checks and the unique username index.
public sealed class UserService(
  IMongoDatabase database,
  IPasswordHasher passwordHasher,
  TimeProvider timeProvider)
{
  public const int MinUsernameLength = 3;
  public const int MaxUsernameLength = 32;
  public const int MinPasswordLength = 8;
  public const int MaxPasswordLength = 128;

  private static readonly Regex UsernamePattern =
    new("^[A-Za-z0-9._-]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

  private readonly IMongoCollection<User> users = database.GetCollection<User>("users");

  private readonly SemaphoreSlim indexGate = new(1, 1);

  // Verified against a throwaway hash when the username does not exist, so a failed login
  // costs the same time whether or not the account exists.
  private readonly Lazy<string> dummyHash = new(() => passwordHasher.Hash(Guid.NewGuid().ToString("N")));

  private bool indexEnsured;

  public async Task<RegistrationResult> RegisterAsync(
    string username, string password, CancellationToken cancellationToken)
  {
    username = (username ?? string.Empty).Trim();

    if (username.Length is < MinUsernameLength or > MaxUsernameLength
        || !UsernamePattern.IsMatch(username))
    {
      return new RegistrationResult(null,
        $"The username must be {MinUsernameLength}-{MaxUsernameLength} characters and use only letters, digits, dots, dashes and underscores.");
    }

    if (password is null || password.Length is < MinPasswordLength or > MaxPasswordLength)
    {
      return new RegistrationResult(null,
        $"The password must be {MinPasswordLength}-{MaxPasswordLength} characters long.");
    }

    await EnsureIndexAsync(cancellationToken);

    var user = new User
    {
      Id = MongoDB.Bson.ObjectId.GenerateNewId(),
      Username = username,
      NormalizedUsername = Normalize(username),
      PasswordHash = passwordHasher.Hash(password),
      CreatedAt = timeProvider.GetUtcNow().UtcDateTime,
    };

    try
    {
      await users.InsertOneAsync(user, cancellationToken: cancellationToken);
    }
    catch (MongoWriteException ex) when (ex.WriteError?.Category == ServerErrorCategory.DuplicateKey)
    {
      return new RegistrationResult(null, "That username is already taken.", UsernameTaken: true);
    }

    return new RegistrationResult(user, null);
  }

  public async Task<User?> ValidateCredentialsAsync(
    string username, string password, CancellationToken cancellationToken)
  {
    if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
    {
      return null;
    }

    var normalized = Normalize(username.Trim());
    var user = await users
      .Find(u => u.NormalizedUsername == normalized)
      .FirstOrDefaultAsync(cancellationToken);

    if (user is null)
    {
      // Burn the same Argon2 work to avoid a username-enumeration timing signal.
      passwordHasher.Verify(password, dummyHash.Value);
      return null;
    }

    return passwordHasher.Verify(password, user.PasswordHash) ? user : null;
  }

  public async Task EnsureIndexAsync(CancellationToken cancellationToken)
  {
    if (indexEnsured)
    {
      return;
    }

    await indexGate.WaitAsync(cancellationToken);
    try
    {
      if (indexEnsured)
      {
        return;
      }

      await users.Indexes.CreateOneAsync(
        new CreateIndexModel<User>(
          Builders<User>.IndexKeys.Ascending(u => u.NormalizedUsername),
          new CreateIndexOptions { Unique = true, Name = "ux_users_normalizedUsername" }),
        cancellationToken: cancellationToken);

      indexEnsured = true;
    }
    finally
    {
      indexGate.Release();
    }
  }

  private static string Normalize(string username) => username.ToLowerInvariant();
}
