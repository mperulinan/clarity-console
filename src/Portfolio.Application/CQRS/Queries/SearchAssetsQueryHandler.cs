using MediatR;
using Portfolio.Application.DTOs;
using Portfolio.Application.Interfaces;

namespace Portfolio.Application.CQRS.Queries;

public class SearchAssetsQueryHandler(IAssetSearchService assetSearchService)
    : IRequestHandler<SearchAssetsQuery, IEnumerable<AssetDto>>
{
    public Task<IEnumerable<AssetDto>> Handle(SearchAssetsQuery request, CancellationToken cancellationToken) =>
        assetSearchService.SearchAsync(request.Query, request.Type);
}
