using MediatR;
using Portfolio.Application.DTOs;

namespace Portfolio.Application.CQRS.Commands;

public record UpdateTransactionCommand(int Id, NewTransactionRequest Request) : IRequest<TransactionDto>;
