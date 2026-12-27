using System.Text.Json;
using System.Text.Json.Serialization;
using JerryWorkstation.Core;
using Microsoft.Data.Sqlite;

namespace JerryWorkstation.Storage;

public sealed record ProjectSummary(Guid Id, string Name, DateTimeOffset UpdatedAt);

[JsonSerializable(typeof(ProjectPlan))]
internal partial class ProjectJsonContext : JsonSerializerContext;

public sealed class ProjectStore(string databasePath)
{
    private readonly string _path = Path.GetFullPath(databasePath);
    private readonly SemaphoreSlim _gate = new(1, 1);

    public Task InitializeAsync() => ExecuteAsync("Initialize", command => command.ExecuteNonQuery());

    public Task SaveAsync(ProjectPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentException.ThrowIfNullOrWhiteSpace(plan.Name);

        // Capture mutable selections before queuing the write. The editor can change immediately.
        var snapshot = plan.Snapshot();
        return ExecuteAsync("Save", command =>
        {
            command.Parameters.AddWithValue("$id", snapshot.Id.ToString("D"));
            command.Parameters.AddWithValue("$name", snapshot.Name);
            command.Parameters.AddWithValue("$updatedAt", DateTimeOffset.UtcNow.UtcTicks);
            command.Parameters.AddWithValue("$document", JsonSerializer.Serialize(snapshot, ProjectJsonContext.Default.ProjectPlan));
            return command.ExecuteNonQuery();
        });
    }

    public Task<ProjectPlan?> LoadAsync(Guid id) => ExecuteAsync<ProjectPlan?>("Load", command =>
    {
        command.Parameters.AddWithValue("$id", id.ToString("D"));
        if (command.ExecuteScalar() is not string document)
            return null;

        var plan = JsonSerializer.Deserialize(document, ProjectJsonContext.Default.ProjectPlan);
        if (plan is null || plan.Id != id || plan.Choices is null || string.IsNullOrWhiteSpace(plan.Name))
            throw new InvalidDataException("项目记录不完整，无法加载。");
        return plan;
    });

    public Task<IReadOnlyList<ProjectSummary>> ListAsync() =>
        ExecuteAsync<IReadOnlyList<ProjectSummary>>("List", command =>
        {
            using var reader = command.ExecuteReader();
            var projects = new List<ProjectSummary>();
            while (reader.Read())
            {
                projects.Add(new ProjectSummary(
                    reader.GetGuid(0), reader.GetString(1), new DateTimeOffset(reader.GetInt64(2), TimeSpan.Zero)));
            }
            return projects;
        });

    public Task DeleteAsync(Guid id) => ExecuteAsync("Delete", command =>
    {
        command.Parameters.AddWithValue("$id", id.ToString("D"));
        return command.ExecuteNonQuery();
    });

    // Microsoft.Data.Sqlite performs synchronous I/O even through its async API.
    // Queue work before dispatch so rapid edits cannot overtake an earlier save.
    private async Task<T> ExecuteAsync<T>(string script, Func<SqliteCommand, T> action)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            return await Task.Run(() =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                var settings = new SqliteConnectionStringBuilder { DataSource = _path, Pooling = false };
                using var connection = new SqliteConnection(settings.ToString());
                connection.Open();
                using var command = connection.CreateCommand();
                using var sql = typeof(ProjectStore).Assembly.GetManifestResourceStream(
                    typeof(ProjectStore), $"Sql.{script}.sql")
                    ?? throw new InvalidOperationException($"找不到数据库脚本 {script}.sql。");
                using var reader = new StreamReader(sql);
                command.CommandText = reader.ReadToEnd();
                return action(command);
            }).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }
}
