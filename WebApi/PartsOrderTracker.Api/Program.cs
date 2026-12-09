using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;
using PartsOrderTracker.Api.Hubs;
using PartsOrderTracker.Api.Options;
using PartsOrderTracker.Api.Services;

var builder = WebApplication.CreateBuilder(args);

//Enable Controller based web API and configure JSON serialization options
builder.Services
  .AddControllers()
  .AddJsonOptions(options =>
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

//CORS: allow the Blazor UI (different origin) to call this API; AllowCredentials is required by SignalR
//Origins come from "Cors:AllowedOrigins" (Cors__AllowedOrigins__0, Cors__AllowedOrigins__1, ...)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
  is { Length: > 0 } configuredOrigins
    ? configuredOrigins
    : ["https://localhost:7053"];

builder.Services.AddCors(options =>
  options.AddPolicy("UiPolicy", policy =>
    policy.WithOrigins(allowedOrigins)
      .AllowAnyHeader()
      .AllowAnyMethod()
      .AllowCredentials()));

//Self-hosted authentication: the API issues and validates its own JWTs, signed with a shared key.
var authOptions = builder.Configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>()
  ?? new AuthOptions();
if (Encoding.UTF8.GetByteCount(authOptions.SigningKey) < AuthOptions.MinimumSigningKeyBytes)
{
  throw new InvalidOperationException(
    "Auth:SigningKey is missing or shorter than 32 bytes. Configure it with .NET User Secrets " +
    "or the Auth__SigningKey environment variable.");
}

builder.Services.Configure<AuthOptions>(builder.Configuration.GetSection(AuthOptions.SectionName));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
  .AddJwtBearer(options =>
  {
    options.MapInboundClaims = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
      ValidateIssuer = true,
      ValidIssuer = authOptions.Issuer,
      ValidateAudience = true,
      ValidAudience = authOptions.Audience,
      ValidateIssuerSigningKey = true,
      IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authOptions.SigningKey)),
      ValidateLifetime = true,
      ClockSkew = TimeSpan.FromSeconds(30),
      NameClaimType = "name",
      RoleClaimType = "role",
    };

    //The browser's SignalR client passes the token in the query string for WebSocket transports.
    options.Events = new JwtBearerEvents
    {
      OnMessageReceived = context =>
      {
        var accessToken = context.Request.Query["access_token"];
        if (!string.IsNullOrEmpty(accessToken)
            && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
        {
          context.Token = accessToken;
        }

        return Task.CompletedTask;
      },
    };
  });
builder.Services.AddAuthorization();

//SignalR: the API hosts the hub itself; the UI connects to /hubs/orders on this app
builder.Services.AddSignalR();

//Mongo db configuration setup
var connectionString = builder.Configuration["MongoDb:ConnectionString"];
if (string.IsNullOrWhiteSpace(connectionString))
{
  throw new InvalidOperationException(
    "MongoDb:ConnectionString is missing. Configure it with .NET User Secrets.");
}

var databaseName = builder.Configuration["MongoDb:DatabaseName"];
if (string.IsNullOrWhiteSpace(databaseName))
{
  throw new InvalidOperationException("MongoDb:DatabaseName is missing.");
}

var notifySecret = builder.Configuration["Internal:NotifySecret"];
if (string.IsNullOrWhiteSpace(notifySecret))
{
  throw new InvalidOperationException(
    "Internal:NotifySecret is missing. Configure it with .NET User Secrets.");
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(connectionString));
builder.Services.AddSingleton(sp =>
  sp.GetRequiredService<IMongoClient>().GetDatabase(databaseName));
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IPasswordHasher, Argon2idPasswordHasher>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<UserService>();
builder.Services.AddSingleton<PartSeeder>();
builder.Services.AddScoped<ICurrentUserService, ClaimsCurrentUserService>();
builder.Services.AddScoped<PartsService>();
builder.Services.AddScoped<OrdersService>();

var app = builder.Build();

//Create the unique username index on startup; registration retries if Mongo is not reachable yet.
await using (var scope = app.Services.CreateAsyncScope())
{
  try
  {
    await scope.ServiceProvider.GetRequiredService<UserService>().EnsureIndexAsync(CancellationToken.None);
  }
  catch (Exception ex)
  {
    app.Logger.LogWarning(ex, "Could not create the users index; it will be retried on first registration.");
  }
}

//Seed the sample catalogue on the first start against an empty database.
await using (var scope = app.Services.CreateAsyncScope())
{
  try
  {
    await scope.ServiceProvider.GetRequiredService<PartSeeder>().SeedAsync(CancellationToken.None);
  }
  catch (Exception ex)
  {
    app.Logger.LogWarning(ex, "Could not seed the sample catalogue; it will be retried on the next start.");
  }
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
  app.MapOpenApi();
  app.UseSwagger();
  app.UseSwaggerUI();
}

//Order matters: UseCors -> UseAuthentication -> UseAuthorization -> endpoints
app.UseCors("UiPolicy");

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

//Every API endpoint requires a signed-in user (anonymous calls get 401); the auth endpoints opt out.
app.MapControllers().RequireAuthorization();

//The UI connects to {ApiBaseUrl}/hubs/orders for live order updates
app.MapHub<OrdersHub>("/hubs/orders").RequireAuthorization();

app.Run();
