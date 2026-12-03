using MediatR;
using Portfolio.Application.DTOs;
using Portfolio.Application.Mappers;
using Portfolio.Domain.Enums;

namespace Portfolio.Application.CQRS.Queries;

public class GetDefaultDisplayCurrencyQueryHandler : IRequestHandler<GetDefaultDisplayCurrencyQuery, AssetDto>
{
    public Task<AssetDto> Handle(GetDefaultDisplayCurrencyQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(FiatCurrency.DefaultDisplayCurrency.ToDto());
}
