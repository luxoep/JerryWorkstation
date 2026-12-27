using System.Text;
using System.Text.Json;
using JerryWorkstation.Core;
using JerryWorkstation.Storage;
using Microsoft.Data.Sqlite;

Console.OutputEncoding = Encoding.UTF8;
var folder = Directory.CreateTempSubdirectory("JerryWorkstation-");
try
{
    var file = Path.Combine(folder.FullName, "新建目录", "project;test.sqlite3");
    var store = new ProjectStore(file);
    await Task.WhenAll(store.InitializeAsync(), store.InitializeAsync());
    Check((await store.ListAsync()).Count == 0 && File.Exists(file), "首次建库、重复初始化与空列表");

    var original = new ProjectPlan
    {
        Name = "Jerry's 仓库 | 入库 📦",
        Notes = "扫码\n离线 & 同步",
        Users = 101,
        WindowsServer = false,
        Mobile = true,
        Realtime = true,
        Offline = true,
        Choices = new() { [Layer.Client] = "react", [Layer.Data] = "sqlite" }
    };
    var save = store.SaveAsync(original);
    original.Choices[Layer.Client] = "vue";
    original = original with { Revision = await save };
    var reopened = new ProjectStore(file);
    await reopened.InitializeAsync();
    var read = await reopened.LoadAsync(original.Id);
    Check(read is not null && read with { Choices = original.Choices } == original
          && read.Choices.Count == 2 && read.Choices[Layer.Client] == "react" && read.Choices[Layer.Data] == "sqlite",
          "跨实例恢复、中文与多行内容、保存瞬间的选型快照");

    var copy = original with { Id = Guid.NewGuid(), Revision = 0 };
    copy = copy with { Revision = await reopened.SaveAsync(copy) };
    Check((await store.ListAsync()).Count(x => x.Name == original.Name) == 2, "重名项目按独立 ID 保存");

    for (int i = 1; i <= 10; i++)
    {
        var revision = await store.SaveAsync(original with { Name = $"第 {i} 版" });
        CheckRevision(original, revision);
        original = original with { Revision = revision };
    }
    var list = await reopened.ListAsync();
    Check(list.Count == 2 && list[0].Id == original.Id && list[0].Name == "第 10 版"
          && list[0].UpdatedAt >= list[1].UpdatedAt
          && (await reopened.LoadAsync(original.Id))?.Name == "第 10 版",
          "连续更新按调用顺序提交，列表按修改时间倒排");

    await Throws<ProjectConflictException>(() => reopened.SaveAsync(read! with { Name = "过期内容" }));
    await Throws<ProjectConflictException>(() => reopened.SaveAsync(original with { Revision = 0 }));
    await Throws<ProjectConflictException>(() => reopened.DeleteAsync(original.Id, read!.Revision));
    Check((await reopened.LoadAsync(original.Id))?.Name == "第 10 版", "过期写入、重复 ID 和过期删除均不会覆盖新版本");

    await reopened.DeleteAsync(original.Id, original.Revision);
    await reopened.DeleteAsync(original.Id);
    await Throws<ProjectConflictException>(() => store.SaveAsync(original));
    Check(await store.LoadAsync(original.Id) is null && (await store.ListAsync()).Single().Id == copy.Id,
          "按 ID 删除、重复删除、保留同名副本");

    // Hold an independent write lock until SaveAsync returns to its caller.
    var settings = new SqliteConnectionStringBuilder { DataSource = file, Pooling = false };
    using var blocker = new SqliteConnection(settings.ToString());
    blocker.Open();
    using var writeLock = blocker.BeginTransaction(deferred: false);
    var pending = store.SaveAsync(copy with { Name = "锁释放后保存" });
    Check(!pending.IsCompleted, "数据库被占用时保存操作立即让出调用线程");
    writeLock.Rollback();
    copy = copy with { Revision = await pending.WaitAsync(TimeSpan.FromSeconds(10)) };
    Check((await store.LoadAsync(copy.Id))?.Name == "锁释放后保存", "解除写锁后提交并恢复");

    async Task<bool> CompeteAsync(ProjectStore writer, string name)
    {
        try { await writer.SaveAsync(copy with { Name = name }); return true; }
        catch (ProjectConflictException) { return false; }
    }
    var winners = await Task.WhenAll(CompeteAsync(store, "A"), CompeteAsync(reopened, "B"));
    Check(winners.Count(x => x) == 1 && (await store.LoadAsync(copy.Id))?.Name == (winners[0] ? "A" : "B"),
        "两个存储实例从同一版本提交时仅一个成功");
    var backups = (await store.ListRecoveryAsync()).Where(x => x.ProjectId == original.Id).ToArray();
    Check(backups.Length == 10 && backups.All(x => !x.IsDraft)
        && (await store.RecoverAsCopyAsync(backups[0].Id)).Name == "第 10 版",
        "按项目保留最近十份历史副本，包含删除前最后版本");
    await CheckUpgradeAndRecovery(folder.FullName);
}
finally
{
    // This unique temporary directory belongs exclusively to this test.
    folder.Delete(recursive: true);
}

static void Check(bool passed, string name)
{
    if (!passed)
        throw new InvalidOperationException(name);
    Console.WriteLine($"PASS  {name}");
}

static void CheckRevision(ProjectPlan before, long revision)
{
    if (revision <= before.Revision) throw new InvalidOperationException("保存后版本未递增。");
}

static async Task Throws<T>(Func<Task> operation) where T : Exception
{
    try { await operation(); }
    catch (T) { return; }
    throw new InvalidOperationException($"Expected {typeof(T).Name}");
}

static void Fixture(string path, string script, ProjectPlan? plan = null)
{
    var settings = new SqliteConnectionStringBuilder { DataSource = path, Pooling = false };
    using var connection = new SqliteConnection(settings.ToString());
    connection.Open();
    using var command = connection.CreateCommand();
    using var stream = typeof(Program).Assembly.GetManifestResourceStream($"JerryWorkstation.Storage.Tests.Sql.{script}.sql")
        ?? throw new FileNotFoundException(script);
    using var reader = new StreamReader(stream);
    command.CommandText = reader.ReadToEnd();
    if (plan is not null)
    {
        command.Parameters.AddWithValue("$id", plan.Id.ToString("D"));
        command.Parameters.AddWithValue("$name", plan.Name);
        command.Parameters.AddWithValue("$document", JsonSerializer.Serialize(plan));
    }
    command.ExecuteNonQuery();
}

static async Task CheckUpgradeAndRecovery(string folder)
{
    var file = Path.Combine(folder, "legacy.sqlite3");
    var recovery = file + ".recovery.sqlite3";
    var old = Studio.New("旧项目") with { Notes = "初始内容" };
    Fixture(file, "Legacy", old);
    var editor = new ProjectStore(file);
    var restarted = new ProjectStore(file);
    await Task.WhenAll(editor.InitializeAsync(), restarted.InitializeAsync());
    var loaded = (await editor.LoadAsync(old.Id))!;
    Check(loaded.Revision == 1 && loaded.Name == old.Name && loaded.Notes == old.Notes
        && !JsonSerializer.Serialize(loaded).Contains("Revision", StringComparison.Ordinal),
        "v2.5.1 数据库并发升级安全，项目内容和 JSON 格式不变");

    await editor.SaveDraftAsync(loaded with { Name = "草稿一" });
    var initial = (await editor.ListRecoveryAsync()).Single();
    var board = Studio.Connect(Studio.Add(Studio.Add(loaded.Design!.Active(), "react"), "aspnet"),
        "react", "aspnet", "HTTPS");
    var latest = loaded with { Name = "草稿二", Design = loaded.Design.WithActive(board) };
    var write = editor.SaveDraftAsync(latest);
    board.Nodes[0] = board.Nodes[0] with { Location = "并发编辑" };
    await write;
    await editor.DeleteRecoveryAsync(initial.Id);
    var draft = (await restarted.ListRecoveryAsync()).Single();
    var recovered = await restarted.RecoverAsCopyAsync(draft.Id);
    Check(initial.IsCurrentSession && !draft.IsCurrentSession && draft.IsDraft && draft.Id != initial.Id
        && recovered.Id != old.Id && recovered.Revision == 0 && recovered.Name == "草稿二"
        && recovered.Design!.Active().Nodes[0].Location != "并发编辑"
        && recovered.Design.Active().Edges.Single().Label == "HTTPS"
        && (await restarted.LoadAsync(old.Id))?.Name == old.Name,
        "异常重启后只读恢复最新草稿，恢复副本具有新 ID，保留图和标注");
    await restarted.SaveDraftAsync(loaded with { Name = "新会话草稿" });
    await restarted.DiscardDraftAsync(old.Id);
    Check((await restarted.ListRecoveryAsync()).Single().Id == draft.Id, "放弃仅清理当前会话草稿");
    await restarted.SaveDraftAsync(loaded with { Name = "保存中的草稿" });
    var newRevision = await restarted.SaveAsync(loaded with { Name = "新版本" });
    await Throws<ProjectConflictException>(() => editor.SaveAsync(loaded));
    var history = await restarted.ListRecoveryAsync();
    var backup = history.Single(x => !x.IsDraft);
    var restored = await restarted.RecoverAsCopyAsync(backup.Id);
    Check(history.Count == 2 && history.Single(x => x.IsDraft).Id == draft.Id
        && restored.Id != old.Id && restored.Revision == 0 && restored.Name == old.Name
        && (await restarted.LoadAsync(old.Id))?.Name == "新版本",
        "保存自动归档旧内容并移除当前草稿，不覆盖其他会话的草稿");
    await restarted.SaveAsync(recovered);
    await restarted.DeleteRecoveryAsync(draft.Id);
    await Throws<InvalidDataException>(() => restarted.RecoverAsCopyAsync(draft.Id));
    Check((await restarted.ListAsync()).Count == 2 && (await restarted.LoadAsync(recovered.Id))?.Name == recovered.Name,
        "草稿另存副本后可显式清除原恢复记录");

    var newFile = Path.Combine(folder, "damaged.sqlite3");
    File.Copy(recovery, newFile + ".recovery.sqlite3");
    await File.WriteAllTextAsync(newFile, "Not SQLite");
    var damaged = new ProjectStore(newFile);
    await Throws<SqliteException>(() => damaged.InitializeAsync());
    Check((await damaged.RecoverAsCopyAsync(backup.Id)).Name == old.Name, "主库不可读时仍可独立读取备份");

    var saved = loaded with { Revision = newRevision, Name = "待保存" };
    await restarted.SaveDraftAsync(saved);
    Fixture(recovery, "DamagedBackup");
    await Throws<InvalidDataException>(() => restarted.RecoverAsCopyAsync(backup.Id));
    await Throws<SqliteException>(() => restarted.SaveAsync(saved));
    Check((await restarted.LoadAsync(old.Id))?.Name == "新版本"
        && (await restarted.ListRecoveryAsync()).Any(x => x.IsDraft && x.Name == "待保存"),
        "损坏的备份拒绝恢复，备份失败时保留主库原件与当前草稿");
}
