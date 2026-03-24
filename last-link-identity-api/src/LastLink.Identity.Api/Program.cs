using System.Text;
using System.Text.Json;
using LastLink.Identity.Infrastructure.DTOs;
using LastLink.Identity.Infrastructure.Persistence;
using LastLink.Identity.Infrastructure.Services;
using LastLink.Identity.Infrastructure.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using OpenTelemetry.Logs;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// OpenTelemetry
var otlpEndpoint = builder.Configuration["OpenTelemetry:Endpoint"] ?? "http://localhost:4317";

builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("LastLink.Identity.Api"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddOtlpExporter(options => options.Endpoint = new Uri(otlpEndpoint)))
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddOtlpExporter(options => options.Endpoint = new Uri(otlpEndpoint)));

builder.Logging.AddOpenTelemetry(logging =>
{
    logging.IncludeScopes = true;
    logging.IncludeFormattedMessage = true;
    logging.AddOtlpExporter(options => options.Endpoint = new Uri(otlpEndpoint));
});

// Serilog
builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

// JSON snake_case
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "LastLink Identity API",
        Version = "v1",
        Description = "API de autenticação e gerenciamento de usuários.",
        Contact = new OpenApiContact
        {
            Name = "Thiago Ribeiro",
            Email = "tlribeiro@outlook.com"
        }
    });
});

// EF Core + PostgreSQL
builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        b => b.MigrationsAssembly(typeof(IdentityDbContext).Assembly.FullName)));

// JWT
var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()!;
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidAudience = jwtSettings.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.SecretKey))
        };
    });

builder.Services.AddAuthorization();

// Service Bus
var serviceBusConnectionString = builder.Configuration.GetConnectionString("ServiceBus")
    ?? throw new InvalidOperationException("Connection string 'ServiceBus' não encontrada.");
builder.Services.AddSingleton(_ => new Azure.Messaging.ServiceBus.ServiceBusClient(serviceBusConnectionString));
builder.Services.AddSingleton<IEventPublisher, ServiceBusEventPublisher>();

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:3000", "http://localhost:5173")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Dapper
var dbConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
builder.Services.AddScoped<System.Data.IDbConnection>(_ =>
{
    var connection = new Npgsql.NpgsqlConnection(dbConnectionString);
    connection.Open();
    return connection;
});

// Serviços
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserSummaryService, UserSummaryService>();
builder.Services.AddScoped<IUserQueryService, UserQueryService>();
builder.Services.AddScoped<IUserSyncService, UserSyncService>();

var app = builder.Build();

// Migration automática em desenvolvimento
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
    await dbContext.Database.MigrateAsync();

    // Seed: usuários padrão
    if (!await dbContext.Users.AnyAsync(u => u.Email == "admin@lastlink.com"))
    {
        dbContext.Users.Add(new LastLink.Identity.Domain.Entities.User
        {
            Id = Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Name = "Super Admin",
            Email = "admin@lastlink.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
            Role = LastLink.Identity.Domain.Enums.UserRole.Admin
        });
    }

    if (!await dbContext.Users.AnyAsync(u => u.Email == "creator@lastlink.com"))
    {
        dbContext.Users.Add(new LastLink.Identity.Domain.Entities.User
        {
            Id = Guid.Parse("00000000-0000-0000-0000-000000000002"),
            Name = "Creator Demo",
            Email = "creator@lastlink.com",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Creator123!"),
            Role = LastLink.Identity.Domain.Enums.UserRole.Creator
        });
    }

    await dbContext.SaveChangesAsync();

    // Sincronizar usuários via Service Bus
    var syncService = scope.ServiceProvider.GetRequiredService<IUserSyncService>();
    await syncService.SyncAllAsync();
}

// Middleware
app.UseCors();
app.UseSerilogRequestLogging();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();

// Saúde
app.MapGet("/api/v1/health", () => Results.Ok(new { status = "Healthy", timestamp = DateTimeOffset.UtcNow }));

// Autenticação
var auth = app.MapGroup("/api/v1/auth");

auth.MapPost("/register", async (RegisterRequest request, IAuthService authService, CancellationToken ct) =>
{
    try
    {
        var result = await authService.RegisterAsync(request, ct);
        return Results.Created($"/api/v1/auth/{result.Id}", result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { status = 400, detail = ex.Message });
    }
});

auth.MapPost("/login", async (LoginRequest request, IAuthService authService, CancellationToken ct) =>
{
    try
    {
        var result = await authService.LoginAsync(request, ct);
        return Results.Ok(result);
    }
    catch (UnauthorizedAccessException ex)
    {
        return Results.Json(new { status = 401, detail = ex.Message }, statusCode: 401);
    }
});

// Usuários
var users = app.MapGroup("/api/v1/users");

users.MapGet("/summary", async (IUserSummaryService summaryService, CancellationToken ct) =>
{
    var result = await summaryService.GetSummaryAsync(ct);
    return Results.Ok(result);
}).RequireAuthorization();

users.MapGet("/", async (
    IUserQueryService queryService,
    string? role,
    string? name,
    int page = 1,
    int page_size = 10,
    CancellationToken ct = default) =>
{
    var result = await queryService.GetPagedAsync(role, name, page, page_size, ct);
    return Results.Ok(result);
}).RequireAuthorization();

users.MapGet("/{id:guid}", async (Guid id, IUserQueryService queryService, CancellationToken ct) =>
{
    var result = await queryService.GetByIdAsync(id, ct);
    return result is not null ? Results.Ok(result) : Results.NotFound();
}).RequireAuthorization();

users.MapPost("/sync", async (IUserSyncService syncService, CancellationToken ct) =>
{
    var count = await syncService.SyncAllAsync(ct);
    return Results.Ok(new { synced = count, message = $"{count} usuários sincronizados." });
}).RequireAuthorization(policy => policy.RequireRole("Admin"));

app.Run();
