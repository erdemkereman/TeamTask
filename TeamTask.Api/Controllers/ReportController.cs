using Microsoft.AspNetCore.Mvc;
using TeamTask.Api.DTOs;
using TeamTask.Api.Interfaces;

namespace TeamTask.Api.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportController : ControllerBase
{
    private readonly IWorkloadService _workloadService;

    public ReportController(IWorkloadService workloadService)
    {
        _workloadService = workloadService;
    }

    [HttpGet("workload")]
    public async Task<ActionResult<List<WorkloadReportResponseDto>>> GetWorkload(
        CancellationToken cancellationToken)
    {
        var report = await _workloadService.GetWorkloadAsync(cancellationToken);
        return Ok(report);
    }
}
