using MediatR;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Application.CQRS.Queries;
using Portfolio.Application.DTOs;

namespace Portfolio.API.Controllers;

[Route("api/[controller]")]
[ApiController]
public class PortfolioController(ISender sender) : ControllerBase
{
    [HttpGet("metrics")]
    public async Task<ActionResult<PortfolioMetricsDto>> GetMetrics(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetPortfolioMetricsQuery(), cancellationToken));

    [HttpGet("tax-report")]
    public async Task<ActionResult<PortfolioReportDto>> GetTaxReport(CancellationToken cancellationToken) =>
        Ok(await sender.Send(new GetPortfolioReportQuery(), cancellationToken));
}
