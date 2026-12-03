using NSubstitute;
using Portfolio.Application.CQRS.Queries;
using Portfolio.Application.DTOs;
using Portfolio.Application.Interfaces;

namespace Portfolio.Application.Tests.CQRS.Queries;

public class SearchAssetsQueryHandlerTests
{
    [Fact]
    public async Task Handle_ValidQuery_DelegatesToAssetSearchService()
    {
        // Arrange
        var searchService = Substitute.For<IAssetSearchService>();
        IEnumerable<AssetDto> expected = [new AssetDto { Symbol = "BTC", Name = "Bitcoin", Type = "crypto" }];
        searchService.SearchAsync("btc", "crypto").Returns(expected);

        var handler = new SearchAssetsQueryHandler(searchService);

        // Act
        var result = await handler.Handle(new SearchAssetsQuery("btc", "crypto"), CancellationToken.None);

        // Assert
        Assert.Single(result);
        Assert.Equal("BTC", result.First().Symbol);
        await searchService.Received(1).SearchAsync("btc", "crypto");
    }
}
