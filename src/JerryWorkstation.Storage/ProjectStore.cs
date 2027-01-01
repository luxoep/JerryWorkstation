using System.Text.Json;
using System.Text.Json.Serialization;
using JerryWorkstation.Core;
using Microsoft.Data.Sqlite;

namespace JerryWorkstation.Storage;

public sealed record ProjectSummary(Guid Id, string Name, DateTimeOffset UpdatedAt);

public sealed class ProjectConflictException()
    : InvalidOperationException(Loc.Pick("项目已被其他操作更新或删除，未覆盖本地记录。请另存副本或重新打开项目。", "This project changed or was deleted. Save a copy or reopen it."));

[JsonSerializable(typeof(ProjectPlan))]
internal partial class ProjectJsonContext : JsonSerializerContext;

public sealed partial class ProjectStore(string databasePath)
{
    private readonly string _path = Path.GetFullPath(databasePath);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly string _session = Guid.NewGuid().ToString("D");

    private enum Database { Projects, Recovery, Both }
    private sealed record StoredRow(string Document, long Revision);

    public Task InitializeAsync() => ExecuteAsync(Database.Projects, connection =>
    {
        // Lock before probing so two first launches cannot both attempt the same migration.
        using var tx = connection.BeginTransaction(deferred: false);
        using var create = Command(connection, "Initialize", tx);
        create.ExecuteNonQuery();
        using var probe = Command(connection, "HasRevision", tx);
        if (Convert.ToInt64(probe.ExecuteScalar()) == 0)
        {
            using var migrate = Command(connection, "AddRevision", tx);
            migrate.ExecuteNonQuery();
        }
        tx.Commit();
        return true;
    });

    // The caller assigns the returned revision to the live plan, even if edits arrived during I/O.
    public Task<long> SaveAsync(ProjectPlan plan)
    {
        var snapshot = Capture(plan);
        return ExecuteAsync(Database.Both, connection =>
        {
            using var tx = connection.BeginTransaction(deferred: false);
            var current = Read(connection, tx, snapshot.Id);
            if ((current?.Revision ?? 0) != snapshot.Revision)
                throw new ProjectConflictException();

            if (current is not null) Archive(connection, tx, snapshot.Id, current);
            var now = DateTimeOffset.UtcNow.UtcTicks;
            // Time-based initial tokens also separate a re-created ID from the original incarnation.
            var revision = Math.Max(now, checked(snapshot.Revision + 1));
            using var command = Command(connection, current is null ? "Insert" : "Save", tx);
            command.Parameters.AddWithValue("$id", snapshot.Id.ToString("D"));
            command.Parameters.AddWithValue("$name", snapshot.Name);
            command.Parameters.AddWithValue("$updatedAt", now);
            command.Parameters.AddWithValue("$document", JsonSerializer.Serialize(snapshot, ProjectJsonContext.Default.ProjectPlan));
            command.Parameters.AddWithValue("$revision", revision);
            if (current is not null) command.Parameters.AddWithValue("$expected", snapshot.Revision);
            if (command.ExecuteNonQuery() != 1) throw new ProjectConflictException();
            DiscardDraft(connection, tx, snapshot.Id);
            tx.Commit();
            return revision;
        });
    }

    private static ProjectPlan Capture(ProjectPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentException.ThrowIfNullOrWhiteSpace(plan.Name);
        if (plan.Id == Guid.Empty || plan.Revision < 0) throw new InvalidDataException(Loc.Pick("项目标识或版本无效。", "Invalid project ID or revision."));
        // Capture mutable selections before queuing the write. The editor can change immediately.
        return plan.Snapshot();
    }

    private static StoredRow? Read(SqliteConnection connection, SqliteTransaction? tx, Guid id)
    {
        using var command = Command(connection, "Load", tx);
        command.Parameters.AddWithValue("$id", id.ToString("D"));
        using var reader = command.ExecuteReader();
        return reader.Read() ? new StoredRow(reader.GetString(0), reader.GetInt64(1)) : null;
    }

    private static ProjectPlan Decode(Guid id, string document)
    {
        var plan = JsonSerializer.Deserialize(document, ProjectJsonContext.Default.ProjectPlan);
        if (plan is null || plan.Id != id || plan.Choices is null || string.IsNullOrWhiteSpace(plan.Name))
            throw new InvalidDataException(Loc.Pick("项目记录不完整，无法加载。", "Incomplete project data."));
        return plan;
    }

    public Task<ProjectPlan?> LoadAsync(Guid id) => ExecuteAsync<ProjectPlan?>(Database.Projects, connection =>
        Read(connection, null, id) is { } row ? Decode(id, row.Document) with { Revision = row.Revision } : null);

    public Task<IReadOnlyList<ProjectSummary>> ListAsync() =>
        ExecuteAsync<IReadOnlyList<ProjectSummary>>(Database.Projects, connection =>
        {
            using var command = Command(connection, "List");
            using var reader = command.ExecuteReader();
            var projects = new List<ProjectSummary>();
            while (reader.Read())
            {
                projects.Add(new ProjectSummary(
                    reader.GetGuid(0), reader.GetString(1), new DateTimeOffset(reader.GetInt64(2), TimeSpan.Zero)));
            }
            return projects;
        });

    public Task DeleteAsync(Guid id, long? expectedRevision = null) => ExecuteAsync(Database.Both, connection =>
    {
        using var tx = connection.BeginTransaction(deferred: false);
        var current = Read(connection, tx, id);
        if (expectedRevision.HasValue && current?.Revision != expectedRevision)
            throw new ProjectConflictException();
        if (current is not null)
        {
            Archive(connection, tx, id, current);
            using var command = Command(connection, "Delete", tx);
            command.Parameters.AddWithValue("$id", id.ToString("D"));
            command.Parameters.AddWithValue("$expected", current.Revision);
            if (command.ExecuteNonQuery() != 1) throw new ProjectConflictException();
            DiscardDraft(connection, tx, id);
        }
        tx.Commit();
        return true;
    });

    private static SqliteCommand Command(SqliteConnection connection, string script, SqliteTransaction? tx = null)
    {
        using var sql = typeof(ProjectStore).Assembly.GetManifestResourceStream(
            typeof(ProjectStore), $"Sql.{script}.sql") ?? throw new InvalidOperationException((Loc.English ? $"Missing database script {script}.sql." : $"找不到数据库脚本 {script}.sql。"));
        using var reader = new StreamReader(sql);
        var command = connection.CreateCommand();
        command.Transaction = tx;
        command.CommandText = reader.ReadToEnd();
        return command;
    }

    // Microsoft.Data.Sqlite performs synchronous I/O even through its async API.
    // Queue work before dispatch so rapid edits cannot overtake an earlier save.
    private async Task<T> ExecuteAsync<T>(Database database, Func<SqliteConnection, T> action)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            return await Task.Run(() =>
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                // Recovery-only work must remain available if the project database is damaged.
                var settings = new SqliteConnectionStringBuilder
                {
                    DataSource = database == Database.Recovery ? ":memory:" : _path,
                    Pooling = false
                };
                using var connection = new SqliteConnection(settings.ToString());
                connection.Open();
                if (database != Database.Projects)
                {
                    using var attach = Command(connection, "AttachRecovery");
                    attach.Parameters.AddWithValue("$path", _path + ".recovery.sqlite3");
                    attach.ExecuteNonQuery();
                    using var schema = Command(connection, "InitializeRecovery");
                    schema.ExecuteNonQuery();
                }
                return action(connection);
            }).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }
}
