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

/// <summary>
/// One step of an equipment recipe. Name, time and alarm flag can be edited in the grid.
/// Status changes are shown live in the list.
/// </summary>
public sealed class JobItem : ViewModelBase
{
    private string _name;
    private int _durationMs;
    private bool _simulateError;
    private JobStatus _status = JobStatus.Waiting;

    public JobItem(string name, int durationMs, bool simulateError = false)
    {
        _name = name;
        _durationMs = durationMs;
        _simulateError = simulateError;
    }

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public int DurationMs
    {
        get => _durationMs;
        set => SetProperty(ref _durationMs, value);
    }

    /// <summary>When true, the simulated equipment raises an alarm during this step.</summary>
    public bool SimulateError
    {
        get => _simulateError;
        set => SetProperty(ref _simulateError, value);
    }

    public JobStatus Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }
}
