using WpfMvvmSample.Models;

namespace WpfMvvmSample.Services;

/// <summary>Storage for recipes and run history. The ViewModel does not know it is SQLite.</summary>
public interface IRecipeRepository
{
    IReadOnlyList<string> GetRecipeNames();

    /// <summary>Returns the steps in order, or null when the recipe does not exist.</summary>
    IReadOnlyList<RecipeStep>? LoadRecipe(string name);

    /// <summary>Creates the recipe, or replaces its steps when the name exists.</summary>
    void SaveRecipe(string name, IReadOnlyList<RecipeStep> steps);

    void AddHistory(RunRecord record);

    /// <summary>Newest first.</summary>
    IReadOnlyList<RunRecord> GetHistory(int limit);
}
