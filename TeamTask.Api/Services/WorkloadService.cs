using TeamTask.Api.DTOs;
using TeamTask.Api.Interfaces;

namespace TeamTask.Api.Services;

public class WorkloadService : IWorkloadService
{
    private readonly IWorkloadRepository _workloadRepository;

    public WorkloadService(IWorkloadRepository workloadRepository)
    {
        _workloadRepository = workloadRepository;
    }

    public async Task<List<WorkloadReportResponseDto>> GetWorkloadAsync(
        CancellationToken cancellationToken = default)
    {
        var summaries = await _workloadRepository
            .GetWorkloadAsync(DateTime.UtcNow, cancellationToken);

        return summaries.Select(summary => new WorkloadReportResponseDto
        {
            UserId = summary.UserId,
            Username = summary.Username,
            OpenTaskCount = summary.OpenTaskCount,
            OverdueTaskCount = summary.OverdueTaskCount,
            AverageCompletionHours = summary.AverageCompletionHours
        }).ToList();
    }
}
