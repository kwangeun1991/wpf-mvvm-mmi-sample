using WpfMvvmSample.Models;
using WpfMvvmSample.Services;

namespace WpfMvvmSample.Tests;

/// <summary>Finishes at once. Fails only for steps marked SimulateError.</summary>
public sealed class InstantEquipmentService : IEquipmentService
{
    public List<string> RunNames { get; } = new();

    public Task RunJobAsync(JobItem job, CancellationToken cancellationToken)
    {
        RunNames.Add(job.Name);

        if (job.SimulateError)
            throw new InvalidOperationException("alarm");

        return Task.CompletedTask;
    }
}

/// <summary>Never finishes by itself. Only a cancel ends it.</summary>
public sealed class BlockingEquipmentService : IEquipmentService
{
    public Task RunJobAsync(JobItem job, CancellationToken cancellationToken)
        => Task.Delay(Timeout.Infinite, cancellationToken);
}
