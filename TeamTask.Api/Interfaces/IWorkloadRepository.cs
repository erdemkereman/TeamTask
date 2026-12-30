using TeamTask.Api.Data.ReadModels;

namespace TeamTask.Api.Interfaces;

public interface IWorkloadRepository
{
    Task<List<WorkloadSummary>> GetWorkloadAsync(
        DateTime utcNow, CancellationToken cancellationToken = default);
}
