using MediatR;
using Microsoft.Extensions.Logging;
using Portfolio.Application.DTOs;
using Portfolio.Application.Interfaces;
using Portfolio.Application.Mappers;
using Portfolio.Domain.Enums;
using Portfolio.Domain.Interfaces;

namespace Portfolio.Application.CQRS.Commands;

public class UpdateTransactionCommandHandler(
    IUnitOfWork uow,
    IBackgroundTaskQueue backgroundQueue,
    ILogger<UpdateTransactionCommandHandler> logger)
    : IRequestHandler<UpdateTransactionCommand, TransactionDto>
{
    public async Task<TransactionDto> Handle(UpdateTransactionCommand command, CancellationToken cancellationToken)
    {
        var transaction = await uow.Transactions.GetByIdAsync(command.Id)
            ?? throw new KeyNotFoundException($"Transaction {command.Id} not found.");

        var request = command.Request;
        var type = TransactionType.FromValue(request.TransactionTypeCode)
            ?? throw new ArgumentException($"Invalid transaction type: {request.TransactionTypeCode}");

        var spotInputCurrency = ParseOptionalFiatCurrency(request.SpotPriceInputCurrency);
        var feeInputCurrency = ParseOptionalFiatCurrency(request.FeePriceInputCurrency);

        transaction.Update(
            date: request.Date,
            transactionType: type,
            fromAssetId: request.FromAssetId,
            toAssetId: request.ToAssetId,
            amountSpent: request.AmountSpent,
            amountReceived: request.AmountReceived,
            spotPriceUSD: request.SpotPriceUSD,
            spotPriceEUR: request.SpotPriceEUR,
            fee: request.Fee,
            feeAssetId: request.FeeAssetId,
            feeSpotPriceUSD: request.FeePriceUSD,
            feeSpotPriceEUR: request.FeePriceEUR,
            spotPriceInputCurrency: spotInputCurrency,
            feePriceInputCurrency: feeInputCurrency,
            notes: request.Notes
        );

        await uow.Transactions.UpdateAsync(transaction);
        await uow.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Updated transaction {TransactionId}.", transaction.Id);

        // Queue a background sync job so the Spot Price updates immediately
        await backgroundQueue.QueueBackgroundWorkItemAsync(new SyncTransactionExchangeRateCommand(transaction.Id));

        return transaction.ToDto();
    }

    private static FiatCurrency? ParseOptionalFiatCurrency(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return null;

        return FiatCurrency.Parse(value)
            ?? throw new ArgumentException($"Invalid fiat currency: {value}");
    }
}
