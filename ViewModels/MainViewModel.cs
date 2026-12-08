using System.Collections.ObjectModel;
using System.Windows.Input;
using WpfMvvmSample.Models;
using WpfMvvmSample.Services;

namespace WpfMvvmSample.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly IEquipmentService _equipment;
    private CancellationTokenSource? _cts;
    private bool _isRunning;
    private bool _includeAlarmJob;
    private string _statusText = "Idle";

    public MainViewModel(IEquipmentService equipment)
    {
        _equipment = equipment;

        StartCommand = new AsyncRelayCommand(RunAllAsync, () => !IsRunning);
        StopCommand = new RelayCommand(() => _cts?.Cancel(), () => IsRunning);
        ResetCommand = new RelayCommand(Reset, () => !IsRunning);

        Reset();
    }

    public ObservableCollection<JobItem> Jobs { get; } = new();
    public ObservableCollection<string> Logs { get; } = new();

    public ICommand StartCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand ResetCommand { get; }

    public bool IsRunning
    {
        get => _isRunning;
        private set => SetProperty(ref _isRunning, value);
    }

    /// <summary>When checked, the recipe contains a step that raises an alarm.</summary>
    public bool IncludeAlarmJob
    {
        get => _includeAlarmJob;
        set
        {
            if (SetProperty(ref _includeAlarmJob, value))
                Reset();
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    private void Reset()
    {
        Jobs.Clear();
        Jobs.Add(new JobItem("Load wafer", 800));
        Jobs.Add(new JobItem("Align", 1000));
        if (IncludeAlarmJob)
            Jobs.Add(new JobItem("Vacuum check", 700, simulateError: true));
        Jobs.Add(new JobItem("Inspect", 1200));
        Jobs.Add(new JobItem("Unload wafer", 800));

        StatusText = "Idle";
        Log("Recipe ready.");
    }

    /// <summary>Public so tests can await the whole run.</summary>
    public async Task RunAllAsync()
    {
        _cts = new CancellationTokenSource();
        IsRunning = true;
        StatusText = "Running";
        Log("Recipe started.");

        try
        {
            foreach (var job in Jobs)
            {
                job.Status = JobStatus.Running;
                Log($"{job.Name}: start");

                try
                {
                    await _equipment.RunJobAsync(job, _cts.Token);
                    job.Status = JobStatus.Done;
                    Log($"{job.Name}: done");
                }
                catch (OperationCanceledException)
                {
                    job.Status = JobStatus.Canceled;
                    Log($"{job.Name}: canceled");
                    StatusText = "Stopped";
                    return;
                }
                catch (Exception ex)
                {
                    job.Status = JobStatus.Failed;
                    Log($"{job.Name}: FAILED - {ex.Message}");
                    StatusText = "Alarm";
                    return;
                }
            }

            StatusText = "Completed";
            Log("Recipe completed.");
        }
        finally
        {
            IsRunning = false;
            _cts.Dispose();
            _cts = null;
        }
    }

    private void Log(string message)
        => Logs.Insert(0, $"{DateTime.Now:HH:mm:ss}  {message}");
}
