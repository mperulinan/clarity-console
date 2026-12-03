using MediatR;
using Portfolio.Application.DTOs;

namespace Portfolio.Application.CQRS.Queries;

public record GetFiatCurrenciesQuery : IRequest<IReadOnlyList<AssetDto>>;
