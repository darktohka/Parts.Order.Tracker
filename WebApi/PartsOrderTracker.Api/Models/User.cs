using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace PartsOrderTracker.Api.Models;

[BsonIgnoreExtraElements]
public sealed class User
{
  [BsonId]
  public ObjectId Id { get; set; }

  // The name the user typed, shown in the UI.
  [BsonElement("username")]
  public string Username { get; set; } = string.Empty;

  // Lower-case username; the unique index lives on this field.
  [BsonElement("normalizedUsername")]
  public string NormalizedUsername { get; set; } = string.Empty;

  // Argon2id PHC string ($argon2id$v=19$m=...,t=...,p=...$salt$hash).
  [BsonElement("passwordHash")]
  public string PasswordHash { get; set; } = string.Empty;

  [BsonElement("createdAt")]
  [BsonDateTimeOptions(Kind = DateTimeKind.Utc)]
  public DateTime CreatedAt { get; set; }
}
