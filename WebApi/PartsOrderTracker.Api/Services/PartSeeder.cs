using MongoDB.Driver;
using PartsOrderTracker.Api.Models;

namespace PartsOrderTracker.Api.Services;

/// <summary>
/// Fills an empty parts catalogue on the first start so a fresh deployment is
/// usable immediately: there is no admin UI for creating parts, so without this
/// a new database would show an empty shop.
///
/// The sample parts reuse the product photos that ship with the Blazor UI
/// (`wwwroot/data/images`), served from the same origin as the SPA, so the
/// catalogue works offline. Seeding only happens when the collection is empty;
/// it never overwrites or duplicates existing data.
/// </summary>
public sealed class PartSeeder(IMongoDatabase database, ILogger<PartSeeder> logger)
{
  private static readonly Part[] SampleParts =
  [
    new()
    {
      ArticleNumber = "BR-001", Name = "Brake disc", Manufacturer = "Brembo",
      Price = 24990m, InStock = true, IsActive = true, Category = "Brake System",
      ImageUrl = "/data/images/brake-disk.jpg",
      Description = "Front brake disc, ventilated",
    },
    new()
    {
      ArticleNumber = "AT-005", Name = "Brake disc rear", Manufacturer = "ATE",
      Price = 18990m, InStock = true, IsActive = true, Category = "Brake System",
      ImageUrl = "/data/images/brake-disk.jpg",
      Description = "Rear brake disc, solid",
    },
    new()
    {
      ArticleNumber = "BO-002", Name = "Oil filter", Manufacturer = "Bosch",
      Price = 4590m, InStock = true, IsActive = true, Category = "Filters",
      ImageUrl = "/data/images/oil-filter.jpg",
      Description = "Engine oil filter",
    },
    new()
    {
      ArticleNumber = "MA-006", Name = "Oil filter premium", Manufacturer = "MANN-FILTER",
      Price = 5290m, InStock = true, IsActive = true, Category = "Filters",
      ImageUrl = "/data/images/oil-filter.jpg",
      Description = "Long-life engine oil filter",
    },
    new()
    {
      ArticleNumber = "MA-003", Name = "Air filter", Manufacturer = "MANN-FILTER",
      Price = 6990m, InStock = false, IsActive = true, Category = "Filters",
      ImageUrl = "/data/images/air-filter.jpg",
      Description = "Panel air filter",
    },
    new()
    {
      ArticleNumber = "BO-007", Name = "Cabin air filter", Manufacturer = "Bosch",
      Price = 5890m, InStock = true, IsActive = true, Category = "Filters",
      ImageUrl = "/data/images/air-filter.jpg",
      Description = "Activated-carbon cabin filter",
    },
    new()
    {
      ArticleNumber = "NG-004", Name = "Spark plug", Manufacturer = "NGK",
      Price = 3490m, InStock = true, IsActive = true, Category = "Ignition",
      ImageUrl = "/data/images/spark-plug.jpg",
      Description = "Iridium spark plug",
    },
    new()
    {
      ArticleNumber = "NG-010", Name = "Spark plug set", Manufacturer = "NGK",
      Price = 12990m, InStock = true, IsActive = true, Category = "Ignition",
      ImageUrl = "/data/images/spark-plug.jpg",
      Description = "Set of four iridium spark plugs",
    },
  ];

  /// <summary>Inserts the sample catalogue when the database has no parts yet.</summary>
  public async Task SeedAsync(CancellationToken cancellationToken = default)
  {
    var parts = database.GetCollection<Part>("parts");

    var alreadyPopulated = await parts.CountDocumentsAsync(
      Builders<Part>.Filter.Empty, new CountOptions { Limit = 1 }, cancellationToken) > 0;
    if (alreadyPopulated)
    {
      return;
    }

    await parts.InsertManyAsync(SampleParts, cancellationToken: cancellationToken);
    logger.LogInformation("Seeded {Count} sample parts into an empty catalogue", SampleParts.Length);
  }
}
