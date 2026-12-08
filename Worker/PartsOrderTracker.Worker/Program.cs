using Microsoft.Extensions.Options;
using MongoDB.Driver;
using PartsOrderTracker.Worker;
using PartsOrderTracker.Worker.Options;
using PartsOrderTracker.Worker.Repositories;
using PartsOrderTracker.Worker.Services;

var builder = Host.CreateApplicationBuilder(args);

//Configuration: bind and validate the "MongoDb" and "Worker" sections at startup
builder.Services.AddOptions<MongoDbOptions>()
  .Bind(builder.Configuration.GetSection("MongoDb"))
  .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectionString),
    "MongoDb:ConnectionString is missing. Configure it with .NET User Secrets.")
  .Validate(o => !string.IsNullOrWhiteSpace(o.DatabaseName),
    "MongoDb:DatabaseName is missing. It must match the API's database.")
  .ValidateOnStart();

builder.Services.AddOptions<WorkerOptions>()
  .Bind(builder.Configuration.GetSection("Worker"))
  .Validate(o => o.PollIntervalSeconds is >= 1 and <= 3600, "Invalid poll interval.")
  .Validate(o => o.ProcessingDelaySeconds is >= 1 and <= 86400, "Invalid processing delay.")
  .Validate(o => o.ErrorDelaySeconds is >= 1 and <= 3600, "Invalid error delay.")
  .Validate(o => o.BatchSize is >= 1 and <= 1000, "BatchSize must be 1..1000.")
  .ValidateOnStart();

builder.Services.AddOptions<ApiOptions>()
  .Bind(builder.Configuration.GetSection("Api"))
  .Validate(o => Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _),
    "Api:BaseUrl must be an absolute URL.")
  .Validate(o => !string.IsNullOrWhiteSpace(o.NotifySecret),
    "Api:NotifySecret is missing. It must match the API's Internal:NotifySecret.")
  .ValidateOnStart();

//Mongo db configuration setup
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IMongoClient>(sp =>
{
  var options = sp.GetRequiredService<IOptions<MongoDbOptions>>().Value;
  var settings = MongoClientSettings.FromConnectionString(options.ConnectionString);
  settings.ServerSelectionTimeout = TimeSpan.FromSeconds(10);
  settings.ConnectTimeout = TimeSpan.FromSeconds(10);
  return new MongoClient(settings);
});
builder.Services.AddSingleton(sp =>
{
  var options = sp.GetRequiredService<IOptions<MongoDbOptions>>().Value;
  return sp.GetRequiredService<IMongoClient>().GetDatabase(options.DatabaseName);
});

//Order processing: repository, API notifier, processor and the polling loop
//(the notifier posts status changes to the API, which broadcasts them to the UI)
builder.Services.AddSingleton(serviceProvider =>
{
  var options = serviceProvider.GetRequiredService<IOptions<ApiOptions>>().Value;
  return new HttpClient
  {
    BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/"),
    Timeout = TimeSpan.FromSeconds(10)
  };
});
builder.Services.AddSingleton<IOrderRepository, MongoOrderRepository>();
builder.Services.AddSingleton<IOrderNotifier, ApiOrderNotifier>();

builder.Services.AddScoped<OrderProcessor>();
builder.Services.AddHostedService<Worker>();

await builder.Build().RunAsync();
