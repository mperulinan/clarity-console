using MediatR;
using Portfolio.Application.DTOs;
using Portfolio.Application.Mappers;
using Portfolio.Domain.Interfaces;

namespace Portfolio.Application.CQRS.Queries;

public class GetAssetsQueryHandler(IUnitOfWork unitOfWork)
    : IRequestHandler<GetAssetsQuery, IReadOnlyList<AssetDto>>
{
    public async Task<IReadOnlyList<AssetDto>> Handle(GetAssetsQuery request, CancellationToken cancellationToken)
    {
        var assets = await unitOfWork.Assets.GetAllAsync();
        return [.. assets.Select(AssetMapper.ToDto)];
    }
}
