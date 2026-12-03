using MediatR;
using Portfolio.Application.DTOs;

namespace Portfolio.Application.CQRS.Queries;

public record SearchAssetsQuery(string Query, string? Type = null) : IRequest<IEnumerable<AssetDto>>;
