using MediatR;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Application.CQRS.Commands;
using Portfolio.Application.CQRS.Queries;
using Portfolio.Application.DTOs;

namespace Portfolio.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AssetController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AssetDto>>> GetAssets(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetAssetsQuery(), cancellationToken));

    [HttpGet("fiat-currencies")]
    public async Task<ActionResult<IReadOnlyList<AssetDto>>> GetFiatCurrencies(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetFiatCurrenciesQuery(), cancellationToken));

    [HttpGet("tax-currency")]
    public async Task<ActionResult<AssetDto>> GetTaxCurrency(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetTaxCurrencyQuery(), cancellationToken));

    [HttpGet("default-currency")]
    public async Task<ActionResult<AssetDto>> GetDefaultCurrency(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetDefaultDisplayCurrencyQuery(), cancellationToken));

    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<AssetDto>>> SearchAssets(
        [FromQuery] string query,
        [FromQuery] string? type = null,
        CancellationToken cancellationToken = default) =>
        Ok(await sender.Send(new SearchAssetsQuery(query, type), cancellationToken));

    [HttpPost("sync")]
    public async Task<ActionResult<AssetDto>> SyncAsset(
        [FromBody] AssetDto request,
        CancellationToken cancellationToken) =>
        Ok(await sender.Send(new SyncAssetCommand(request), cancellationToken));

    [HttpGet("{id:guid}/price")]
    public async Task<ActionResult<decimal>> GetSpotPrice(
        Guid id,
        [FromQuery] string fiatCurrency,
        [FromQuery] DateTime? date = null,
        CancellationToken cancellationToken = default)
    {
        var price = await sender.Send(new GetAssetSpotPriceQuery(id, fiatCurrency, date), cancellationToken);
        return price is null ? NotFound() : Ok(price);
    }
}
