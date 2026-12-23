using GameVerse.Api.Data;
using GameVerse.Api.Endpoints;
using GameVerse.Api.Infrastructure;
using GameVerse.Api.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Storage: DATABASE_URL (Postgres) in production, SQLite for local runs.
var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (!string.IsNullOrWhiteSpace(databaseUrl))
        options.UseNpgsql(ConnectionStrings.FromDatabaseUrl(databaseUrl));
    else
        options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=gameverse.db");
});

var rapidApi = RapidApiOptions.FromEnvironment();
builder.Services.AddSingleton(rapidApi);
builder.Services.AddHttpClient<RapidApiClient>(client => client.Timeout = TimeSpan.FromSeconds(20));
builder.Services.AddScoped<Catalogue>();

// Only the deployed page may call this API from a browser. CORS_ORIGINS replaces the list.
var corsOrigins = (Environment.GetEnvironmentVariable("CORS_ORIGINS")
                   ?? builder.Configuration["Cors:Origins"]
                   ?? "https://gameverse-ng.onrender.com,http://localhost:4200")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddProblemResponses();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    options.ForwardLimit = 1;
});

var app = builder.Build();

app.UseProblemResponses();
app.UseRouting();

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["Referrer-Policy"] = "no-referrer";
    headers["X-Frame-Options"] = "DENY";
    headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
    if (!app.Environment.IsDevelopment())
        headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
    await next();
});

app.UseForwardedHeaders();
app.UseCors();

// The schema reaches Postgres by deploying; SQLite takes the model directly for local runs.
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (string.IsNullOrWhiteSpace(databaseUrl))
        await db.Database.EnsureCreatedAsync();
    else
        await db.Database.MigrateAsync();
    app.Logger.LogInformation("Database ready at {Database} ({Provider})",
        db.Database.GetDbConnection().Database, db.Database.ProviderName);
}

app.MapGet("/api/health", async (AppDbContext db, Catalogue catalogue, RapidApiOptions options) =>
{
    int games;
    DateTimeOffset? syncedAt = null;
    try
    {
        games = await db.Games.CountAsync();
        syncedAt = (await db.SyncStates.AsNoTracking().FirstOrDefaultAsync())?.LastSyncedAt;
    }
    catch (Exception)
    {
        games = -1;
    }
    return Results.Ok(new
    {
        status = "ok",
        games,
        lastSyncedAt = syncedAt,
        catalogueKey = options.IsConfigured ? "set" : "missing",
        storage = string.IsNullOrWhiteSpace(databaseUrl) ? "sqlite" : "postgres",
        timeUtc = DateTime.UtcNow
    });
}).WithTags("Health").WithSummary("Liveness, how many games are stored, and whether the catalogue key is present");

app.MapGameEndpoints();

// A known route with the wrong method must answer 405 with Allow, so the 404 is written after routing.
app.Use(async (ctx, next) =>
{
    await next();
    if (ctx.Response.StatusCode == StatusCodes.Status404NotFound && !ctx.Response.HasStarted && ctx.GetEndpoint() is null)
    {
        ctx.Response.ContentType = "application/problem+json";
        await ctx.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(new
        {
            type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
            title = "Not found",
            status = StatusCodes.Status404NotFound,
            detail = $"No endpoint matches {ctx.Request.Method} {ctx.Request.Path}.",
            instance = ctx.Request.Path.Value,
            traceId = ctx.TraceIdentifier
        }));
    }
});

app.Run();

// The test project hosts the API in-process; this makes the top-level Program visible to it.
public partial class Program { }
