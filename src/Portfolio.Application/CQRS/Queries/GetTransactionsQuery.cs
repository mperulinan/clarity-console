using MediatR;
using Portfolio.Application.DTOs;

namespace Portfolio.Application.CQRS.Queries;

public record GetTransactionsQuery : IRequest<IReadOnlyList<TransactionDto>>;
