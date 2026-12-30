using TeamTask.Api.DTOs;

namespace TeamTask.Api.Interfaces;

public interface IWorkloadService
{
    Task<List<WorkloadReportResponseDto>> GetWorkloadAsync(
        CancellationToken cancellationToken = default);
}
