using System.IO;
using Microsoft.Data.Sqlite;
using WpfMvvmSample.Models;
using WpfMvvmSample.Services;

namespace WpfMvvmSample.Tests;

public sealed class SqliteRecipeRepositoryTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"mmi-test-{Guid.NewGuid():N}.db");

    private SqliteRecipeRepository Create() => new(_path);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_path))
            File.Delete(_path);
    }

    [Fact]
    public void Saved_recipe_round_trips_in_order()
    {
        var repository = Create();
        var steps = new List<RecipeStep>
        {
            new("Load wafer", 800, false),
            new("Align", 1000, true),
            new("Unload wafer", 500, false)
        };

        repository.SaveRecipe("Test", steps);

        Assert.Equal(steps, repository.LoadRecipe("Test"));
    }

    [Fact]
    public void Saving_the_same_name_replaces_the_steps()
    {
        var repository = Create();
        repository.SaveRecipe("Test", new[] { new RecipeStep("A", 1, false), new RecipeStep("B", 2, false) });

        repository.SaveRecipe("Test", new[] { new RecipeStep("C", 3, false) });

        var loaded = repository.LoadRecipe("Test");
        Assert.Equal(new[] { new RecipeStep("C", 3, false) }, loaded);
        Assert.Equal(new[] { "Test" }, repository.GetRecipeNames());
    }

    [Fact]
    public void Missing_recipe_returns_null()
    {
        Assert.Null(Create().LoadRecipe("Nope"));
    }

    [Fact]
    public void Recipe_names_are_sorted()
    {
        var repository = Create();
        repository.SaveRecipe("Beta", new[] { new RecipeStep("A", 1, false) });
        repository.SaveRecipe("Alpha", new[] { new RecipeStep("A", 1, false) });

        Assert.Equal(new[] { "Alpha", "Beta" }, repository.GetRecipeNames());
    }

    [Fact]
    public void Data_survives_opening_the_database_again()
    {
        Create().SaveRecipe("Kept", new[] { new RecipeStep("A", 1, false) });

        var reopened = Create();

        Assert.Contains("Kept", reopened.GetRecipeNames());
    }

    [Fact]
    public void Names_with_quotes_are_stored_safely()
    {
        var repository = Create();
        var name = "x'); DROP TABLE Recipes;--";

        repository.SaveRecipe(name, new[] { new RecipeStep("A", 1, false) });

        Assert.Contains(name, repository.GetRecipeNames());
        Assert.NotNull(repository.LoadRecipe(name));
    }

    [Fact]
    public void History_is_returned_newest_first_and_respects_the_limit()
    {
        var repository = Create();
        var start = new DateTime(2026, 12, 8, 10, 0, 0);
        repository.AddHistory(new RunRecord("R", start, "Completed", ""));
        repository.AddHistory(new RunRecord("R", start.AddMinutes(1), "Alarm", "Align: alarm"));
        repository.AddHistory(new RunRecord("R", start.AddMinutes(2), "Stopped", "Inspect canceled"));

        var newestTwo = repository.GetHistory(2);

        Assert.Equal(2, newestTwo.Count);
        Assert.Equal("Stopped", newestTwo[0].Result);
        Assert.Equal("Alarm", newestTwo[1].Result);
        Assert.Equal(start.AddMinutes(1), newestTwo[1].StartedAt);
    }
}
