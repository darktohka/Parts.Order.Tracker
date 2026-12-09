using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace PartsOrderTracker.Api.Services;

// Argon2id with the OWASP-recommended "second option" parameters (19 MiB, 2 iterations, 1 lane).
// The hash is stored as a PHC string, so the parameters and salt travel with the hash and can be
// tuned later without a schema change.
public sealed class Argon2idPasswordHasher : IPasswordHasher
{
  private const int SaltBytes = 16;
  private const int HashBytes = 32;
  private const int MemorySizeKib = 19 * 1024;
  private const int Iterations = 2;
  private const int Parallelism = 1;
  private const string AlgorithmId = "argon2id";
  private const string Prefix = "$argon2id$v=19$";

  // Guards against a tampered/oversized hash string turning verification into a memory bomb.
  private const int MaxMemorySizeKib = 1024 * 1024;
  private const int MaxIterations = 16;
  private const int MaxParallelism = 16;

  public string Hash(string password)
  {
    var salt = RandomNumberGenerator.GetBytes(SaltBytes);
    var hash = Derive(password, salt, MemorySizeKib, Iterations, Parallelism, HashBytes);

    return string.Create(
      CultureInfo.InvariantCulture,
      $"{Prefix}m={MemorySizeKib},t={Iterations},p={Parallelism}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}");
  }

  public bool Verify(string password, string passwordHash)
  {
    if (!TryParse(passwordHash, out var parsed))
    {
      return false;
    }

    var actual = Derive(password, parsed.Salt, parsed.MemorySizeKib, parsed.Iterations, parsed.Parallelism, parsed.Hash.Length);
    return CryptographicOperations.FixedTimeEquals(actual, parsed.Hash);
  }

  private static byte[] Derive(
    string password, byte[] salt, int memorySizeKib, int iterations, int parallelism, int length)
  {
    using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
    {
      Salt = salt,
      MemorySize = memorySizeKib,
      Iterations = iterations,
      DegreeOfParallelism = parallelism,
    };

    return argon2.GetBytes(length);
  }

  private static bool TryParse(string encoded, out ParsedHash parsed)
  {
    parsed = default;

    // $argon2id$v=19$m=19456,t=2,p=1$<salt>$<hash>
    var parts = encoded.Split('$');
    if (parts.Length != 6 || parts[0].Length != 0 || parts[1] != AlgorithmId || parts[2] != "v=19")
    {
      return false;
    }

    if (!TryParseParameters(parts[3], out var memorySizeKib, out var iterations, out var parallelism))
    {
      return false;
    }

    byte[] salt;
    byte[] hash;
    try
    {
      salt = Convert.FromBase64String(parts[4]);
      hash = Convert.FromBase64String(parts[5]);
    }
    catch (FormatException)
    {
      return false;
    }

    if (salt.Length is < 8 or > 64 || hash.Length is < 16 or > 64)
    {
      return false;
    }

    parsed = new ParsedHash(salt, hash, memorySizeKib, iterations, parallelism);
    return true;
  }

  private static bool TryParseParameters(
    string encoded, out int memorySizeKib, out int iterations, out int parallelism)
  {
    memorySizeKib = 0;
    iterations = 0;
    parallelism = 0;

    foreach (var pair in encoded.Split(','))
    {
      var separator = pair.IndexOf('=');
      if (separator <= 0
          || !int.TryParse(pair.AsSpan(separator + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var value))
      {
        return false;
      }

      switch (pair[..separator])
      {
        case "m":
          memorySizeKib = value;
          break;
        case "t":
          iterations = value;
          break;
        case "p":
          parallelism = value;
          break;
        default:
          return false;
      }
    }

    return memorySizeKib is >= 1024 and <= MaxMemorySizeKib
      && iterations is >= 1 and <= MaxIterations
      && parallelism is >= 1 and <= MaxParallelism;
  }

  private readonly record struct ParsedHash(
    byte[] Salt, byte[] Hash, int MemorySizeKib, int Iterations, int Parallelism);
}
