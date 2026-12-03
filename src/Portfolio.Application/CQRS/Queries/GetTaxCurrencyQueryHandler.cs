using MediatR;
using Portfolio.Application.DTOs;
using Portfolio.Application.Mappers;
using Portfolio.Domain.Enums;

namespace Portfolio.Application.CQRS.Queries;

public class GetTaxCurrencyQueryHandler : IRequestHandler<GetTaxCurrencyQuery, AssetDto>
{
    public Task<AssetDto> Handle(GetTaxCurrencyQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(FiatCurrency.TaxCurrency.ToDto());
}
