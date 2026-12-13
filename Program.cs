using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var databasePath = builder.Configuration["DB_PATH"] ?? "/app/data/tasks.db";
var databaseDirectory = Path.GetDirectoryName(databasePath);
if (!string.IsNullOrWhiteSpace(databaseDirectory))
{
    Directory.CreateDirectory(databaseDirectory);
}

await InitializeDatabaseAsync(databasePath);

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/health", async () =>
{
    await using var connection = new SqliteConnection($"Data Source={databasePath}");
    await connection.OpenAsync();
    await using var command = connection.CreateCommand();
    command.CommandText = "SELECT 1;";
    await command.ExecuteScalarAsync();
    return Results.Ok(new { status = "healthy" });
});

app.MapGet("/api/tasks", async () =>
{
    var tasks = new List<TaskItem>();
    await using var connection = new SqliteConnection($"Data Source={databasePath}");
    await connection.OpenAsync();

    await using var command = connection.CreateCommand();
    command.CommandText = """
        SELECT id, title, description, is_completed, created_at
        FROM tasks
        ORDER BY id DESC;
        """;

    await using var reader = await command.ExecuteReaderAsync();
    while (await reader.ReadAsync())
    {
        tasks.Add(new TaskItem(
            reader.GetInt64(0),
            reader.GetString(1),
            reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
            reader.GetInt64(3) == 1,
            reader.GetString(4)));
    }

    return Results.Ok(tasks);
});

app.MapPost("/api/tasks", async (CreateTaskRequest request) =>
{
    var title = request.Title?.Trim();
    if (string.IsNullOrWhiteSpace(title))
    {
        return Results.BadRequest(new { error = "Назва завдання є обов'язковою." });
    }

    if (title.Length > 100)
    {
        return Results.BadRequest(new { error = "Назва не може перевищувати 100 символів." });
    }

    var description = request.Description?.Trim() ?? string.Empty;
    if (description.Length > 500)
    {
        return Results.BadRequest(new { error = "Опис не може перевищувати 500 символів." });
    }

    await using var connection = new SqliteConnection($"Data Source={databasePath}");
    await connection.OpenAsync();
    await using var command = connection.CreateCommand();
    command.CommandText = """
        INSERT INTO tasks (title, description, is_completed, created_at)
        VALUES ($title, $description, 0, $createdAt)
        RETURNING id;
        """;
    command.Parameters.AddWithValue("$title", title);
    command.Parameters.AddWithValue("$description", description);
    command.Parameters.AddWithValue("$createdAt", DateTime.UtcNow.ToString("O"));

    var id = Convert.ToInt64(await command.ExecuteScalarAsync());
    return Results.Created($"/api/tasks/{id}", new { id, title, description, isCompleted = false });
});

app.MapPatch("/api/tasks/{id:long}/toggle", async (long id) =>
{
    await using var connection = new SqliteConnection($"Data Source={databasePath}");
    await connection.OpenAsync();
    await using var command = connection.CreateCommand();
    command.CommandText = """
        UPDATE tasks
        SET is_completed = CASE WHEN is_completed = 0 THEN 1 ELSE 0 END
        WHERE id = $id;
        """;
    command.Parameters.AddWithValue("$id", id);

    var changed = await command.ExecuteNonQueryAsync();
    return changed == 0 ? Results.NotFound() : Results.NoContent();
});

app.MapDelete("/api/tasks/{id:long}", async (long id) =>
{
    await using var connection = new SqliteConnection($"Data Source={databasePath}");
    await connection.OpenAsync();
    await using var command = connection.CreateCommand();
    command.CommandText = "DELETE FROM tasks WHERE id = $id;";
    command.Parameters.AddWithValue("$id", id);

    var changed = await command.ExecuteNonQueryAsync();
    return changed == 0 ? Results.NotFound() : Results.NoContent();
});

app.Run();

static async Task InitializeDatabaseAsync(string path)
{
    await using var connection = new SqliteConnection($"Data Source={path}");
    await connection.OpenAsync();
    await using var command = connection.CreateCommand();
    command.CommandText = """
        CREATE TABLE IF NOT EXISTS tasks (
            id INTEGER PRIMARY KEY AUTOINCREMENT,
            title TEXT NOT NULL CHECK(length(title) <= 100),
            description TEXT NOT NULL DEFAULT '',
            is_completed INTEGER NOT NULL DEFAULT 0,
            created_at TEXT NOT NULL
        );
        """;
    await command.ExecuteNonQueryAsync();
}

public sealed record CreateTaskRequest(string? Title, string? Description);
public sealed record TaskItem(long Id, string Title, string Description, bool IsCompleted, string CreatedAt);
