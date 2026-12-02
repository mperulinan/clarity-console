using System.Text.Json.Serialization;
using Ardalis.SmartEnum.SystemTextJson;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Portfolio.API.BackgroundServices;
using Portfolio.API.Middleware;
using Portfolio.Application.CQRS.Queries;
using Portfolio.Application.Interfaces;
using Portfolio.Application.Mappers;
using Portfolio.Application.Services;
using Portfolio.Domain.Enums;
using Portfolio.Domain.Interfaces;
using Portfolio.Domain.Services;
using Portfolio.Infrastructure.Caching;
using Portfolio.Infrastructure.ExternalServices;
using Portfolio.Infrastructure.ImportParsers;
using Portfolio.Infrastructure.Persistence;
using Portfolio.Infrastructure.Persistence.Repositories;

namespace Portfolio.API.Extensions;

/// <summary>
/// Modular service registration helpers for the API composition root.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(GetPortfolioMetricsQuery).Assembly));

        services.AddScoped<IAssetSearchService, AssetSearchService>();
        services.AddScoped<IAssetSynchronizationService, AssetSynchronizationService>();
        services.AddScoped<IImportAssetResolver, ImportAssetResolver>();
        services.AddScoped<IImportTickerResolver, ImportTickerResolver>();
        services.AddScoped<IImportPreviewClassifier, ImportPreviewClassifier>();
        services.AddScoped<IBrokerTransactionMapper, DegiroBrokerTransactionMapper>();
        services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();

        services.AddScoped<IInventoryCalculator, InventoryCalculator>();
        services.AddScoped<IAssetMarketDataService, AssetMarketDataService>();
        services.AddScoped<IPortfolioMetricsCalculator, PortfolioMetricsCalculator>();

        return services;
    }

    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PortfolioContext>(options =>
        {
            var connection = configuration.GetConnectionString("Portfolio");
            options.UseSqlServer(connection, b => b.MigrationsAssembly("Portfolio.Infrastructure"));
        });

        services.AddMemoryCache();
        services.AddHttpClient();

        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IAssetRepository, AssetRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddSingleton<IImportPreviewStore, MemoryCacheImportPreviewStore>();
        services.AddScoped<ITransactionImportParser, DegiroTransactionParser>();
        services.AddScoped<IExchangeRateProvider, FrankfurterExchangeRateProvider>();

        return services;
    }

    public static IServiceCollection AddMarketDataProviders(this IServiceCollection services)
    {
        services.AddScoped<CoinGeckoProvider>();
        services.AddScoped<TwelveDataProvider>();

        services.AddCachedPriceProvider<CoinGeckoProvider>(AssetType.Crypto);
        services.AddCachedPriceProvider<TwelveDataProvider>(AssetType.Stock);
        services.AddCachedPriceProvider<TwelveDataProvider>(AssetType.Etf);
        services.AddScoped<IAssetPriceProviderFactory, KeyedAssetPriceProviderFactory>();

        services.AddScoped<IAssetLogoProvider>(sp => sp.GetRequiredService<TwelveDataProvider>());

        services.AddCachedSearchProvider<CoinGeckoProvider>();
        services.AddCachedSearchProvider<TwelveDataProvider>();

        services.AddScoped<IAssetCatalogProvider>(sp => sp.GetRequiredService<CoinGeckoProvider>());
        services.AddScoped<IAssetCatalogProvider>(sp => sp.GetRequiredService<TwelveDataProvider>());

        return services;
    }

    public static IServiceCollection AddBackgroundWorkers(this IServiceCollection services)
    {
        services.AddHostedService<AssetCatalogSyncBackgroundService>();
        services.AddHostedService<ExchangeRateSyncBackgroundService>();
        services.AddHostedService<QueuedHostedService>();

        return services;
    }

    public static IServiceCollection AddApiServices(this IServiceCollection services, string corsPolicyName)
    {
        services.AddCors(options =>
        {
            options.AddPolicy(
                name: corsPolicyName,
                policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
        });

        services.AddExceptionHandler<ArgumentExceptionHandler>();
        services.AddProblemDetails();

        services.AddControllers()
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.NumberHandling =
                    JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString;
                options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
                options.JsonSerializerOptions.Converters.Add(new SmartEnumValueConverter<TransactionType, string>());
            });

        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();

        return services;
    }

    private static IServiceCollection AddCachedPriceProvider<TProvider>(
        this IServiceCollection services,
        AssetType assetType)
        where TProvider : class, IAssetPriceProvider
    {
        return services.AddKeyedScoped<IAssetPriceProvider>(assetType.Value, (sp, _) =>
            new AssetPriceCacheService(
                sp.GetRequiredService<TProvider>(),
                sp.GetRequiredService<IMemoryCache>(),
                sp.GetRequiredService<ILogger<AssetPriceCacheService>>()));
    }

    private static IServiceCollection AddCachedSearchProvider<TProvider>(this IServiceCollection services)
        where TProvider : class, IAssetSearchProvider
    {
        return services.AddScoped<IAssetSearchProvider>(sp =>
            new AssetSearchCacheService(
                sp.GetRequiredService<TProvider>(),
                sp.GetRequiredService<IMemoryCache>(),
                sp.GetRequiredService<ILogger<AssetSearchCacheService>>()));
    }
}
