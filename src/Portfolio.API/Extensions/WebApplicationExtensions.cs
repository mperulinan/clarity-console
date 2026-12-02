using Portfolio.Domain.Enums;
using Portfolio.Infrastructure.Persistence;

namespace Portfolio.API.Extensions;

/// <summary>
/// Middleware pipeline and startup initialization helpers for <see cref="WebApplication"/>.
/// </summary>
public static class WebApplicationExtensions
{
    public static WebApplication UseApiPipeline(this WebApplication app, string corsPolicyName)
    {
        app.UseDefaultFiles();
        app.UseStaticFiles();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseCors(corsPolicyName);
        app.UseExceptionHandler();
        app.UseAuthorization();

        app.MapControllers();
        app.MapFallbackToFile("/index.html");

        return app;
    }

    public static WebApplication SyncFiatAssetMetadata(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PortfolioContext>();

        var fiatAssets = db.Assets.Where(a => a.Type == AssetType.Fiat).ToList();
        var changed = false;

        foreach (var fiat in fiatAssets)
        {
            var fiatEnum = FiatCurrency.List.FirstOrDefault(f =>
                string.Equals(f.Value, fiat.ExternalId, StringComparison.OrdinalIgnoreCase));

            if (fiatEnum is null)
                continue;

            if (fiat.Name != fiatEnum.Name || fiat.Symbol != fiatEnum.Symbol || fiat.ImageUrl != fiatEnum.ImageUrl)
            {
                fiat.UpdateMetadata(fiatEnum.Symbol, fiatEnum.Name, fiatEnum.ImageUrl);
                changed = true;
            }
        }

        if (changed)
            db.SaveChanges();

        return app;
    }
}
