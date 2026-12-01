using MediatR;

namespace Portfolio.Application.CQRS.Commands;

public record DeleteTransactionCommand(int Id) : IRequest;
