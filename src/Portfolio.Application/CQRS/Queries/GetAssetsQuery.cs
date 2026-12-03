using MediatR;
using Portfolio.Application.DTOs;

namespace Portfolio.Application.CQRS.Queries;

public record GetAssetsQuery : IRequest<IReadOnlyList<AssetDto>>;
