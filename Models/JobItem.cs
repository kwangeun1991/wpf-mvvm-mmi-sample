using WpfMvvmSample.ViewModels;

namespace WpfMvvmSample.Models;

public enum JobStatus
{
    Waiting,
    Running,
    Done,
    Failed,
    Canceled
}

/// <summary>One step of an equipment recipe. Status changes are shown live in the list.</summary>
public sealed class JobItem : ViewModelBase
{
    private JobStatus _status = JobStatus.Waiting;

    public JobItem(string name, int durationMs, bool simulateError = false)
    {
        Name = name;
        DurationMs = durationMs;
        SimulateError = simulateError;
    }

    public string Name { get; }
    public int DurationMs { get; }
    public bool SimulateError { get; }

    public JobStatus Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }
}
