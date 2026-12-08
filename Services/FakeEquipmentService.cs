using WpfMvvmSample.Models;

namespace WpfMvvmSample.Services;

/// <summary>Simulated equipment: waits for the job duration, and fails on request.</summary>
public sealed class FakeEquipmentService : IEquipmentService
{
    public async Task RunJobAsync(JobItem job, CancellationToken cancellationToken)
    {
        await Task.Delay(job.DurationMs, cancellationToken);

        if (job.SimulateError)
            throw new InvalidOperationException($"Equipment alarm during '{job.Name}'.");
    }
}
