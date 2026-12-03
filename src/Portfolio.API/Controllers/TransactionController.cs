using MediatR;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Application.CQRS.Commands;
using Portfolio.Application.CQRS.Queries;
using Portfolio.Application.DTOs;

namespace Portfolio.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class TransactionController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TransactionDto>>> GetTransactions(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetTransactionsQuery(), cancellationToken));

    [HttpGet("processed")]
    public async Task<ActionResult<IEnumerable<ProcessedTransactionDto>>> GetProcessedTransactions(
        [FromQuery] string? currency = null,
        CancellationToken cancellationToken = default) =>
        Ok(await sender.Send(new GetProcessedTransactionsQuery(currency), cancellationToken));

    [HttpGet("{id}")]
    public async Task<ActionResult<TransactionDto>> GetTransaction(int id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetTransactionByIdQuery(id), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("{id}/processed")]
    public async Task<ActionResult<ProcessedTransactionDto>> GetProcessedTransaction(int id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProcessedTransactionByIdQuery(id), cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<TransactionDto>> PostTransaction(
        NewTransactionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await sender.Send(new AddTransactionCommand(request), cancellationToken));

    [HttpPut("{id}")]
    public async Task<ActionResult<TransactionDto>> PutTransaction(
        int id,
        NewTransactionRequest request,
        CancellationToken cancellationToken) =>
        Ok(await sender.Send(new UpdateTransactionCommand(id, request), cancellationToken));

    [HttpDelete("{id}")]
    public async Task<ActionResult> DeleteTransaction(int id, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteTransactionCommand(id), cancellationToken);
        return NoContent();
    }

    [HttpGet("types")]
    public async Task<ActionResult<IReadOnlyList<TransactionTypeDto>>> GetTransactionTypes(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetTransactionTypesQuery(), cancellationToken));
}
