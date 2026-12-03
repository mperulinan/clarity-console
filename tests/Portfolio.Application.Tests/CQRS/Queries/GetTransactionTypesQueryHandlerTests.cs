using Portfolio.Application.CQRS.Queries;
using Portfolio.Domain.Enums;

namespace Portfolio.Application.Tests.CQRS.Queries;

public class GetTransactionTypesQueryHandlerTests
{
    [Fact]
    public async Task Handle_Always_ReturnsAllTransactionTypesMappedToDtos()
    {
        // Arrange
        var handler = new GetTransactionTypesQueryHandler();

        // Act
        var result = await handler.Handle(new GetTransactionTypesQuery(), CancellationToken.None);

        // Assert
        Assert.Equal(TransactionType.List.Count, result.Count);
        Assert.Contains(result, t => t.Value == TransactionType.Swap.Value && t.RequiresFromAsset && t.RequiresToAsset);
        Assert.Contains(result, t => t.Value == TransactionType.Deposit.Value && !t.RequiresFromAsset && t.RequiresToAsset);
    }
}
