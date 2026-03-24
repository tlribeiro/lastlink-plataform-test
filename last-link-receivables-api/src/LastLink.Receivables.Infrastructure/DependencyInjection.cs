using System.Text;
using Azure.Messaging.ServiceBus;
using LastLink.Receivables.Application.Interfaces;
using LastLink.Receivables.Application.Services;
using LastLink.Receivables.Domain.Ports.Repositories;
using LastLink.Receivables.Infrastructure.Services;
using LastLink.Receivables.Infrastructure.Authentication;
using LastLink.Receivables.Infrastructure.Messaging;
using LastLink.Receivables.Infrastructure.Persistence;
using LastLink.Receivables.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace LastLink.Receivables.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddPersistence(configuration)
            .AddMessageBus(configuration)
            .AddAuth(configuration);

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));

        return services;
    }

    private static IServiceCollection AddPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' não encontrada.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName)));

        services.AddScoped<System.Data.IDbConnection>(_ =>
        {
            var connection = new Npgsql.NpgsqlConnection(connectionString);
            connection.Open();
            return connection;
        });

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IAdvanceRequestRepository, AdvanceRequestRepository>();
        services.AddScoped<ICreatorBalanceRepository, CreatorBalanceRepository>();
        services.AddScoped<IPlatformAccountRepository, PlatformAccountRepository>();
        services.AddScoped<IAdvanceHistoryRepository, AdvanceHistoryRepository>();
        services.AddScoped<IBalanceTransactionRepository, BalanceTransactionRepository>();
        services.AddScoped<ICreatorReferenceRepository, CreatorReferenceRepository>();
        services.AddScoped<IBalanceService, BalanceService>();
        services.AddScoped<ITaxService, TaxService>();
        services.AddScoped<IAdvanceProcessingService, AdvanceProcessingService>();
        services.AddScoped<IAdvanceCalculationService, AdvanceCalculationService>();

        return services;
    }

    private static IServiceCollection AddMessageBus(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("ServiceBus")
            ?? throw new InvalidOperationException("Connection string 'ServiceBus' não encontrada.");

        var serviceBusOptions = configuration
            .GetSection(ServiceBusOptions.SectionName)
            .Get<ServiceBusOptions>() ?? new ServiceBusOptions();

        services.AddSingleton(serviceBusOptions);
        services.AddSingleton<IServiceBusSettings>(serviceBusOptions);
        services.AddSingleton(_ => new ServiceBusClient(connectionString));
        services.AddSingleton<IServiceBusPublisher, ServiceBusPublisher>();
        services.AddHostedService<AdvanceProcessingConsumer>();
        services.AddHostedService<UserCreatedConsumer>();

        return services;
    }

    private static IServiceCollection AddAuth(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtConfig = configuration
            .GetSection(JwtConfiguration.SectionName)
            .Get<JwtConfiguration>()
            ?? throw new InvalidOperationException("Seção de configuração JWT não encontrada.");

        services.AddSingleton(jwtConfig);

        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtConfig.Issuer,
                    ValidAudience = jwtConfig.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtConfig.SecretKey))
                };
            });

        services.AddAuthorization();

        return services;
    }
}
