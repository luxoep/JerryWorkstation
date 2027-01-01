using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using JerryWorkstation.Core;
using Microsoft.Data.Sqlite;

namespace JerryWorkstation.Storage;

public sealed record RecoveryEntry(Guid Id, Guid ProjectId, string Name, DateTimeOffset UpdatedAt,
    bool IsDraft, bool IsCurrentSession);

public sealed partial class ProjectStore
{
    public Task SaveDraftAsync(ProjectPlan plan)
    {
        var snapshot = Capture(plan);
        return ExecuteAsync(Database.Recovery, connection =>
        {
            var document = JsonSerializer.Serialize(snapshot, ProjectJsonContext.Default.ProjectPlan);
            WriteRecovery(connection, null, snapshot.Id, snapshot.Name, document, _session);
            return true;
        });
    }

    public Task DiscardDraftAsync(Guid projectId) =>
        ExecuteAsync(Database.Recovery, connection => DiscardDraft(connection, null, projectId));

    private int DiscardDraft(SqliteConnection connection, SqliteTransaction? tx, Guid projectId)
    {
        using var command = Command(connection, "DiscardDraft", tx);
        command.Parameters.AddWithValue("$project", projectId.ToString("D"));
        command.Parameters.AddWithValue("$session", _session);
        return command.ExecuteNonQuery();
    }

    // Keep the exact bytes of the preceding document. The attached database participates
    // in the same transaction as the replacement, so failed archiving cancels the save.
    private static void Archive(SqliteConnection connection, SqliteTransaction tx, Guid projectId, StoredRow row)
    {
        var plan = Decode(projectId, row.Document);
        WriteRecovery(connection, tx, projectId, plan.Name, row.Document, null);
        using var prune = Command(connection, "PruneBackups", tx);
        prune.Parameters.AddWithValue("$project", projectId.ToString("D"));
        prune.ExecuteNonQuery();
    }

    private static byte[] Digest(string document) => SHA256.HashData(Encoding.UTF8.GetBytes(document));

    private static void WriteRecovery(SqliteConnection connection, SqliteTransaction? tx,
        Guid projectId, string name, string document, string? session)
    {
        using var command = Command(connection, "WriteRecovery", tx);
        command.Parameters.AddWithValue("$id", Guid.NewGuid().ToString("D"));
        command.Parameters.AddWithValue("$project", projectId.ToString("D"));
        command.Parameters.AddWithValue("$session", (object?)session ?? DBNull.Value);
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$time", DateTimeOffset.UtcNow.UtcTicks);
        command.Parameters.AddWithValue("$document", document);
        command.Parameters.AddWithValue("$hash", Digest(document));
        if (command.ExecuteNonQuery() != 1) throw new IOException(Loc.Pick("未能写入项目恢复副本。", "Could not save a recovery copy."));
    }

    public Task<IReadOnlyList<RecoveryEntry>> ListRecoveryAsync() =>
        ExecuteAsync<IReadOnlyList<RecoveryEntry>>(Database.Recovery, connection =>
        {
            using var command = Command(connection, "ListRecovery");
            using var reader = command.ExecuteReader();
            var entries = new List<RecoveryEntry>();
            while (reader.Read())
            {
                string? session = reader.IsDBNull(4) ? null : reader.GetString(4);
                entries.Add(new RecoveryEntry(reader.GetGuid(0), reader.GetGuid(1), reader.GetString(2),
                    new DateTimeOffset(reader.GetInt64(3), TimeSpan.Zero), session != null, session == _session));
            }
            return entries;
        });

    public Task<ProjectPlan> RecoverAsCopyAsync(Guid entryId) =>
        ExecuteAsync(Database.Recovery, connection =>
        {
            using var command = Command(connection, "ReadRecovery");
            command.Parameters.AddWithValue("$id", entryId.ToString("D"));
            using var reader = command.ExecuteReader();
            if (!reader.Read()) throw new InvalidDataException(Loc.Pick("恢复记录已变更，请刷新列表。", "Recovery records changed. Refresh the list."));
            var document = reader.GetString(2);
            if (!Digest(document).AsSpan().SequenceEqual((byte[])reader[3]))
                throw new InvalidDataException(Loc.Pick("恢复记录未通过完整性校验，原项目未更改。", "Integrity check failed. The original project is intact."));
            var plan = Decode(reader.GetGuid(0), document);
            if (plan.Name != reader.GetString(1)) throw new InvalidDataException(Loc.Pick("恢复记录的项目名称不匹配。", "Recovery project names do not match."));
            // Validation and legacy upgrades happen before the caller can replace the live editor.
            return Studio.Upgrade(plan) with { Id = Guid.NewGuid(), Revision = 0 };
        });

    public Task DeleteRecoveryAsync(Guid entryId) => ExecuteAsync(Database.Recovery, connection =>
    {
        using var command = Command(connection, "DeleteRecovery");
        command.Parameters.AddWithValue("$id", entryId.ToString("D"));
        return command.ExecuteNonQuery();
    });
}
