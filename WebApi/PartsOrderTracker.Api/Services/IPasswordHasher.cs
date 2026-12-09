namespace PartsOrderTracker.Api.Services;

public interface IPasswordHasher
{
  // Returns a self-describing hash that contains the algorithm, parameters and salt.
  string Hash(string password);

  bool Verify(string password, string passwordHash);
}
