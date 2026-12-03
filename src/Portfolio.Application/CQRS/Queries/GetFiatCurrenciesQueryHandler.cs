using MediatR;
using Portfolio.Application.DTOs;
using Portfolio.Application.Mappers;
using Portfolio.Domain.Enums;

namespace Portfolio.Application.CQRS.Queries;

public class GetFiatCurrenciesQueryHandler : IRequestHandler<GetFiatCurrenciesQuery, IReadOnlyList<AssetDto>>
{
    public Task<IReadOnlyList<AssetDto>> Handle(GetFiatCurrenciesQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<AssetDto> currencies = FiatCurrency.List.Select(AssetMapper.ToDto).ToList();
        return Task.FromResult(currencies);
    }
}
