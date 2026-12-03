using Portfolio.Application.CQRS.Queries;
using Portfolio.Application.Tests.Fakes;
using Portfolio.Domain.Entities;
using Portfolio.Domain.Enums;

namespace Portfolio.Application.Tests.CQRS.Queries;

public class GetAssetsQueryHandlerTests
{
    [Fact]
    public async Task Handle_WithAssetsInRepository_ReturnsMappedAssetDtos()
    {
        // Arrange
        var uow = new FakeUnitOfWork();
        await uow.Assets.AddAsync(new Asset("BTC", "Bitcoin", "bitcoin", "https://example.com/btc.png", AssetType.Crypto));
        await uow.Assets.AddAsync(new Asset("AAPL", "Apple Inc.", "AAPL", null, AssetType.Stock));

        var handler = new GetAssetsQueryHandler(uow);

        // Act
        var result = await handler.Handle(new GetAssetsQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(result, a => a.Symbol == "BTC" && a.Type == AssetType.Crypto.Value);
        Assert.Contains(result, a => a.Symbol == "AAPL" && a.Type == AssetType.Stock.Value);
    }

    [Fact]
    public async Task Handle_EmptyRepository_ReturnsEmptyList()
    {
        // Arrange
        var uow = new FakeUnitOfWork();
        var handler = new GetAssetsQueryHandler(uow);

        // Act
        var result = await handler.Handle(new GetAssetsQuery(), CancellationToken.None);

        // Assert
        Assert.Empty(result);
    }
}
