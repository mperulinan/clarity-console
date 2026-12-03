using MediatR;
using Portfolio.Application.DTOs;
using Portfolio.Domain.Enums;

namespace Portfolio.Application.CQRS.Queries;

public class GetTransactionTypesQueryHandler : IRequestHandler<GetTransactionTypesQuery, IReadOnlyList<TransactionTypeDto>>
{
    public Task<IReadOnlyList<TransactionTypeDto>> Handle(GetTransactionTypesQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<TransactionTypeDto> types = TransactionType.List
            .Select(t => new TransactionTypeDto
            {
                Value = t.Value,
                Name = t.Name,
                RequiresFromAsset = t.RequiresFromAsset,
                RequiresToAsset = t.RequiresToAsset,
                RequiresSpotPrice = t.RequiresSpotPrice
            })
            .ToList();

        return Task.FromResult(types);
    }
}
