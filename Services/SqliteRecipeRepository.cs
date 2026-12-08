using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using WpfMvvmSample.Models;

namespace WpfMvvmSample.Services;

public sealed class SqliteRecipeRepository : IRecipeRepository
{
    private readonly string _connectionString;

    public SqliteRecipeRepository(string databasePath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Pooling = false
        }.ToString();

        EnsureSchema();
    }

    public IReadOnlyList<string> GetRecipeNames()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Name FROM Recipes ORDER BY Name";

        var names = new List<string>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            names.Add(reader.GetString(0));
        return names;
    }

    public IReadOnlyList<RecipeStep>? LoadRecipe(string name)
    {
        using var connection = Open();

        using (var exists = connection.CreateCommand())
        {
            exists.CommandText = "SELECT 1 FROM Recipes WHERE Name = $name";
            exists.Parameters.AddWithValue("$name", name);
            if (exists.ExecuteScalar() is null)
                return null;
        }

        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT Name, DurationMs, SimulateError FROM RecipeSteps " +
            "WHERE RecipeName = $name ORDER BY Position";
        command.Parameters.AddWithValue("$name", name);

        var steps = new List<RecipeStep>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            steps.Add(new RecipeStep(reader.GetString(0), reader.GetInt32(1), reader.GetInt32(2) != 0));
        return steps;
    }

    public void SaveRecipe(string name, IReadOnlyList<RecipeStep> steps)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        using (var insert = connection.CreateCommand())
        {
            insert.Transaction = transaction;
            insert.CommandText = "INSERT OR IGNORE INTO Recipes (Name) VALUES ($name)";
            insert.Parameters.AddWithValue("$name", name);
            insert.ExecuteNonQuery();
        }

        using (var delete = connection.CreateCommand())
        {
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM RecipeSteps WHERE RecipeName = $name";
            delete.Parameters.AddWithValue("$name", name);
            delete.ExecuteNonQuery();
        }

        for (var position = 0; position < steps.Count; position++)
        {
            using var insertStep = connection.CreateCommand();
            insertStep.Transaction = transaction;
            insertStep.CommandText =
                "INSERT INTO RecipeSteps (RecipeName, Position, Name, DurationMs, SimulateError) " +
                "VALUES ($recipe, $position, $name, $duration, $error)";
            insertStep.Parameters.AddWithValue("$recipe", name);
            insertStep.Parameters.AddWithValue("$position", position);
            insertStep.Parameters.AddWithValue("$name", steps[position].Name);
            insertStep.Parameters.AddWithValue("$duration", steps[position].DurationMs);
            insertStep.Parameters.AddWithValue("$error", steps[position].SimulateError ? 1 : 0);
            insertStep.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public void AddHistory(RunRecord record)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO RunHistory (RecipeName, StartedAt, Result, Message) " +
            "VALUES ($recipe, $started, $result, $message)";
        command.Parameters.AddWithValue("$recipe", record.RecipeName);
        command.Parameters.AddWithValue("$started", record.StartedAt.ToString("o", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$result", record.Result);
        command.Parameters.AddWithValue("$message", record.Message);
        command.ExecuteNonQuery();
    }

    public IReadOnlyList<RunRecord> GetHistory(int limit)
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT RecipeName, StartedAt, Result, Message FROM RunHistory ORDER BY Id DESC LIMIT $limit";
        command.Parameters.AddWithValue("$limit", limit);

        var records = new List<RunRecord>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var started = DateTime.Parse(reader.GetString(1), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            records.Add(new RunRecord(reader.GetString(0), started, reader.GetString(2), reader.GetString(3)));
        }
        return records;
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private void EnsureSchema()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Recipes (
                Name TEXT PRIMARY KEY
            );
            CREATE TABLE IF NOT EXISTS RecipeSteps (
                RecipeName    TEXT    NOT NULL,
                Position      INTEGER NOT NULL,
                Name          TEXT    NOT NULL,
                DurationMs    INTEGER NOT NULL,
                SimulateError INTEGER NOT NULL,
                PRIMARY KEY (RecipeName, Position)
            );
            CREATE TABLE IF NOT EXISTS RunHistory (
                Id         INTEGER PRIMARY KEY AUTOINCREMENT,
                RecipeName TEXT NOT NULL,
                StartedAt  TEXT NOT NULL,
                Result     TEXT NOT NULL,
                Message    TEXT NOT NULL
            );
            """;
        command.ExecuteNonQuery();
    }
}
