using System.Collections.ObjectModel;
using System.Windows.Input;
using WpfMvvmSample.Models;
using WpfMvvmSample.Services;

namespace WpfMvvmSample.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private const string DefaultRecipeName = "Default";
    private const int MaxDurationMs = 600_000;
    private const int HistoryLimit = 50;

    private readonly IEquipmentService _equipment;
    private readonly IRecipeRepository _repository;
    private CancellationTokenSource? _cts;
    private bool _isRunning;
    private string _statusText = "Idle";
    private string _recipeName = DefaultRecipeName;
    private string? _selectedRecipe;
    private JobItem? _selectedJob;

    public MainViewModel(IEquipmentService equipment, IRecipeRepository repository)
    {
        _equipment = equipment;
        _repository = repository;

        if (equipment is ITrafficSource source)
            source.Traffic += OnTraffic;

        StartCommand = new AsyncRelayCommand(RunAllAsync, () => !IsRunning);
        StopCommand = new RelayCommand(() => _cts?.Cancel(), () => IsRunning);
        ResetCommand = new RelayCommand(ResetStatuses, () => !IsRunning);
        SaveRecipeCommand = new RelayCommand(SaveRecipe, () => !IsRunning);
        AddStepCommand = new RelayCommand(AddStep, () => !IsRunning);
        RemoveStepCommand = new RelayCommand(RemoveStep, () => !IsRunning && SelectedJob != null);
        MoveUpCommand = new RelayCommand(() => MoveStep(-1), () => !IsRunning && SelectedJob != null);
        MoveDownCommand = new RelayCommand(() => MoveStep(1), () => !IsRunning && SelectedJob != null);

        InitializeRecipes();
        RefreshHistory();
    }

    public ObservableCollection<JobItem> Jobs { get; } = new();
    public ObservableCollection<string> Logs { get; } = new();
    public ObservableCollection<string> SecsLog { get; } = new();
    public ObservableCollection<string> RecipeNames { get; } = new();
    public ObservableCollection<RunRecord> History { get; } = new();

    public ICommand StartCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand ResetCommand { get; }
    public ICommand SaveRecipeCommand { get; }
    public ICommand AddStepCommand { get; }
    public ICommand RemoveStepCommand { get; }
    public ICommand MoveUpCommand { get; }
    public ICommand MoveDownCommand { get; }

    public bool IsRunning
    {
        get => _isRunning;
        private set => SetProperty(ref _isRunning, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>Name used by Save. Also shown in the run history.</summary>
    public string RecipeName
    {
        get => _recipeName;
        set => SetProperty(ref _recipeName, value);
    }

    /// <summary>The recipe picked in the list. Picking one loads it.</summary>
    public string? SelectedRecipe
    {
        get => _selectedRecipe;
        set
        {
            if (SetProperty(ref _selectedRecipe, value) && value != null && !IsRunning)
                LoadRecipe(value);
        }
    }

    public JobItem? SelectedJob
    {
        get => _selectedJob;
        set => SetProperty(ref _selectedJob, value);
    }

    // ---- Recipe editing and storage ----

    private void InitializeRecipes()
    {
        RefreshRecipeNames();

        if (RecipeNames.Count == 0)
        {
            AddDefaultSteps();
            RecipeName = DefaultRecipeName;
            SaveRecipe();
            return;
        }

        var first = RecipeNames.Contains(DefaultRecipeName) ? DefaultRecipeName : RecipeNames[0];
        LoadRecipe(first);
        SelectRecipeWithoutLoading(first);
    }

    private void AddDefaultSteps()
    {
        Jobs.Clear();
        Jobs.Add(new JobItem("Load wafer", 800));
        Jobs.Add(new JobItem("Align", 1000));
        Jobs.Add(new JobItem("Inspect", 1200));
        Jobs.Add(new JobItem("Unload wafer", 800));
    }

    private void LoadRecipe(string name)
    {
        var steps = _repository.LoadRecipe(name);
        if (steps == null)
        {
            Log($"Recipe '{name}' was not found.");
            return;
        }

        Jobs.Clear();
        foreach (var step in steps)
            Jobs.Add(new JobItem(step.Name, step.DurationMs, step.SimulateError));

        SelectedJob = null;
        RecipeName = name;
        StatusText = "Idle";
        Log($"Recipe '{name}' loaded ({steps.Count} steps).");
    }

    private void SaveRecipe()
    {
        var name = RecipeName.Trim();
        if (name.Length == 0)
        {
            Log("Enter a recipe name before saving.");
            return;
        }

        var error = ValidateRecipe();
        if (error != null)
        {
            Log($"Not saved: {error}");
            return;
        }

        var steps = Jobs.Select(j => new RecipeStep(j.Name.Trim(), j.DurationMs, j.SimulateError)).ToList();
        _repository.SaveRecipe(name, steps);

        RecipeName = name;
        RefreshRecipeNames();
        SelectRecipeWithoutLoading(name);
        Log($"Recipe '{name}' saved ({steps.Count} steps).");
    }

    private void RefreshRecipeNames()
    {
        RecipeNames.Clear();
        foreach (var name in _repository.GetRecipeNames())
            RecipeNames.Add(name);
    }

    private void SelectRecipeWithoutLoading(string name)
    {
        _selectedRecipe = name;
        OnPropertyChanged(nameof(SelectedRecipe));
    }

    private void AddStep()
    {
        var step = new JobItem("New step", 1000);
        Jobs.Add(step);
        SelectedJob = step;
    }

    private void RemoveStep()
    {
        if (SelectedJob == null)
            return;

        Jobs.Remove(SelectedJob);
        SelectedJob = null;
    }

    private void MoveStep(int offset)
    {
        if (SelectedJob == null)
            return;

        var index = Jobs.IndexOf(SelectedJob);
        var target = index + offset;
        if (index < 0 || target < 0 || target >= Jobs.Count)
            return;

        var moved = SelectedJob;
        Jobs.Move(index, target);
        SelectedJob = moved;
    }

    /// <summary>Returns a message when the recipe cannot run or be saved, otherwise null.</summary>
    private string? ValidateRecipe()
    {
        if (Jobs.Count == 0)
            return "The recipe has no steps.";

        foreach (var job in Jobs)
        {
            if (string.IsNullOrWhiteSpace(job.Name))
                return "Every step needs a name.";

            if (job.DurationMs < 0 || job.DurationMs > MaxDurationMs)
                return $"'{job.Name}': time must be between 0 and {MaxDurationMs} ms.";
        }

        return null;
    }

    // ---- Running ----

    private void ResetStatuses()
    {
        foreach (var job in Jobs)
            job.Status = JobStatus.Waiting;

        StatusText = "Idle";
        Log("Statuses reset.");
    }

    /// <summary>Public so tests can await the whole run.</summary>
    public async Task RunAllAsync()
    {
        var error = ValidateRecipe();
        if (error != null)
        {
            StatusText = "Invalid recipe";
            Log(error);
            return;
        }

        foreach (var job in Jobs)
            job.Status = JobStatus.Waiting;

        _cts = new CancellationTokenSource();
        IsRunning = true;
        StatusText = "Running";
        Log("Recipe started.");

        var startedAt = DateTime.Now;
        var result = "Completed";
        var message = "";

        try
        {
            foreach (var job in Jobs.ToList())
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
                    result = "Stopped";
                    message = $"{job.Name} canceled";
                    break;
                }
                catch (Exception ex)
                {
                    job.Status = JobStatus.Failed;
                    Log($"{job.Name}: FAILED - {ex.Message}");
                    result = "Alarm";
                    message = $"{job.Name}: {ex.Message}";
                    break;
                }
            }

            StatusText = result;
            if (result == "Completed")
                Log("Recipe completed.");
        }
        finally
        {
            IsRunning = false;
            _cts.Dispose();
            _cts = null;
            SaveHistory(startedAt, result, message);
        }
    }

    // ---- History and logs ----

    private void SaveHistory(DateTime startedAt, string result, string message)
    {
        try
        {
            var name = string.IsNullOrWhiteSpace(RecipeName) ? "(unsaved)" : RecipeName.Trim();
            _repository.AddHistory(new RunRecord(name, startedAt, result, message));
            RefreshHistory();
        }
        catch (Exception ex)
        {
            Log($"History was not saved: {ex.Message}");
        }
    }

    private void RefreshHistory()
    {
        History.Clear();
        foreach (var record in _repository.GetHistory(HistoryLimit))
            History.Add(record);
    }

    private void OnTraffic(string line)
    {
        SecsLog.Insert(0, $"{DateTime.Now:HH:mm:ss}  {line}");
        while (SecsLog.Count > 300)
            SecsLog.RemoveAt(SecsLog.Count - 1);
    }

    private void Log(string message)
        => Logs.Insert(0, $"{DateTime.Now:HH:mm:ss}  {message}");
}
