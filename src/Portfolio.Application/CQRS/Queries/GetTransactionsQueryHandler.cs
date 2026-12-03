using MediatR;
using Portfolio.Application.DTOs;
using Portfolio.Application.Mappers;
using Portfolio.Domain.Interfaces;

namespace Portfolio.Application.CQRS.Queries;

public class GetTransactionsQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetTransactionsQuery, IReadOnlyList<TransactionDto>>
{
    public async Task<IReadOnlyList<TransactionDto>> Handle(GetTransactionsQuery request, CancellationToken cancellationToken)
    {
        var transactions = await unitOfWork.Transactions.GetAllAsync();
        return [.. transactions
            .OrderBy(t => t.Date)
            .Select(TransactionMapper.ToDto)];
    }
}
