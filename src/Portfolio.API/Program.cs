using Portfolio.API.Extensions;

const string CorsPolicyName = "_myAllowSpecificOrigins";

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplicationServices()
    .AddInfrastructureServices(builder.Configuration)
    .AddMarketDataProviders()
    .AddBackgroundWorkers()
    .AddApiServices(CorsPolicyName);

var app = builder.Build();

app.UseApiPipeline(CorsPolicyName);
app.SyncFiatAssetMetadata();

app.Run();
