using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;
using Trading.Api.Contracts;
using Trading.Api.Data;
using Trading.Api.Diagnostics;
using Trading.Api.Services;

var builder = WebApplication.CreateBuilder(args);
var diagnosticLogBuffer = new DiagnosticLogBuffer();
builder.Services.AddSingleton(diagnosticLogBuffer);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ ";
});
builder.Logging.AddProvider(new DiagnosticLogProvider(diagnosticLogBuffer));
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var connectionString = builder.Configuration.GetConnectionString("Trading")
    ?? "Server=localhost,1433;Database=DemoTrading;User Id=sa;Password=Local_only_ChangeMe_123!;Encrypt=False;TrustServerCertificate=True";
builder.Services.AddDbContext<TradingDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<TradingService>();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration["FrontendOrigin"] ?? "http://localhost:5173")
    .AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseCors();
app.Use(async (context, next) =>
{
    var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault();
    if (string.IsNullOrWhiteSpace(correlationId)) correlationId = context.TraceIdentifier;
    context.Items["CorrelationId"] = correlationId;
    context.Response.Headers["X-Correlation-ID"] = correlationId;
    using (app.Logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        await next();
});

app.MapGet("/health/live", () => Results.Ok(new { status = "live" }));
app.MapGet("/health/ready", async (TradingDbContext db) =>
{
    try { return await db.Database.CanConnectAsync() ? Results.Ok(new { status = "ready" }) : Results.StatusCode(503); }
    catch { return Results.StatusCode(503); }
});
app.MapGet("/api/v1/account", async (TradingDbContext db) => await db.Accounts.AsNoTracking().SingleAsync(x => x.Id == "demo"));
app.MapGet("/api/v1/limits", async (TradingDbContext db) => await db.TradingLimits.AsNoTracking().SingleAsync(x => x.AccountId == "demo"));
app.MapGet("/api/v1/orders", async (TradingDbContext db) => await db.Orders.AsNoTracking().OrderByDescending(x => x.CreatedAt).ToListAsync());
app.MapGet("/api/v1/orders/{id:guid}", async (Guid id, TradingDbContext db) =>
{
    var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.AccountId == "demo");
    return order is null ? Results.NotFound(new ApiError("not_found", "Order was not found.")) : Results.Ok(order);
});
app.MapPost("/api/v1/orders", async (CreateOrderRequest request, TradingService service, HttpContext context) =>
    ToHttp(await service.CreateOrder(request, (string)context.Items["CorrelationId"]!)));
app.MapPut("/api/v1/orders/{id:guid}", async (Guid id, AmendOrderRequest request, TradingService service, HttpContext context) =>
    ToHttp(await service.AmendOrder(id, request, (string)context.Items["CorrelationId"]!)));
app.MapPost("/api/v1/orders/{id:guid}/cancel", async (Guid id, TradingService service, HttpContext context) =>
    ToHttp(await service.CancelOrder(id, (string)context.Items["CorrelationId"]!)));
app.MapPost("/api/v1/orders/{id:guid}/fills", async (Guid id, SimulateFillRequest request, TradingService service, HttpContext context) =>
    ToHttp(await service.SimulateFill(id, request, (string)context.Items["CorrelationId"]!)));
app.MapGet("/api/v1/fills", async (TradingDbContext db) => await db.Fills.AsNoTracking().OrderByDescending(x => x.OccurredAt).ToListAsync());
app.MapGet("/api/v1/positions", async (TradingDbContext db) => await db.Positions.AsNoTracking().OrderBy(x => x.Symbol).ToListAsync());
app.MapGet("/api/v1/audit", async (TradingDbContext db, int? take) => await db.AuditEvents.AsNoTracking()
    .OrderByDescending(x => x.OccurredAt).Take(Math.Clamp(take ?? 100, 1, 500)).ToListAsync());
if (app.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("DiagnosticsEnabled"))
    app.MapGet("/api/v1/diagnostics/logs", (int? take, DiagnosticLogBuffer logs) => Results.Ok(logs.Read(take ?? 100)));

try
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
    await db.Database.EnsureCreatedAsync();
    app.Logger.LogInformation("Demo trading database initialized. Simulation mode only.");
}
catch (Exception exception)
{
    app.Logger.LogError(exception, "Database initialization failed");
    throw;
}

app.Run();

static IResult ToHttp<T>(ServiceResult<T> result) => result.Succeeded
    ? Results.Ok(result.Value)
    : Results.Json(new ApiError(result.Code ?? "request_failed", result.Error ?? "Request failed."), statusCode: result.StatusCode);
