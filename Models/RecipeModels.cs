namespace WpfMvvmSample.Models;

/// <summary>A recipe step as stored in the database (no runtime status).</summary>
public sealed record RecipeStep(string Name, int DurationMs, bool SimulateError);

/// <summary>One finished (or stopped) run, stored in the run history.</summary>
public sealed record RunRecord(string RecipeName, DateTime StartedAt, string Result, string Message)
{
    public string Display =>
        $"{StartedAt:MM-dd HH:mm:ss}  {RecipeName}  {Result}" +
        (Message.Length > 0 ? $"  ({Message})" : "");
}
