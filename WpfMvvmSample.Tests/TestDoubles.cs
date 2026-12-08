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

/// <summary>Keeps recipes and history in memory, so ViewModel tests need no database.</summary>
public sealed class InMemoryRecipeRepository : IRecipeRepository
{
    private readonly Dictionary<string, List<RecipeStep>> _recipes = new();
    private readonly List<RunRecord> _history = new();

    public IReadOnlyList<string> GetRecipeNames() => _recipes.Keys.OrderBy(n => n).ToList();

    public IReadOnlyList<RecipeStep>? LoadRecipe(string name)
        => _recipes.TryGetValue(name, out var steps) ? steps.ToList() : null;

    public void SaveRecipe(string name, IReadOnlyList<RecipeStep> steps)
        => _recipes[name] = steps.ToList();

    public void AddHistory(RunRecord record) => _history.Add(record);

    public IReadOnlyList<RunRecord> GetHistory(int limit)
        => Enumerable.Reverse(_history).Take(limit).ToList();
}
