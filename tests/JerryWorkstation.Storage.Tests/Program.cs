using System.Text;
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
    await save;
    var reopened = new ProjectStore(file);
    await reopened.InitializeAsync();
    var read = await reopened.LoadAsync(original.Id);
    Check(read is not null && read with { Choices = original.Choices } == original
          && read.Choices.Count == 2 && read.Choices[Layer.Client] == "react" && read.Choices[Layer.Data] == "sqlite",
          "跨实例恢复、中文与多行内容、保存瞬间的选型快照");

    var copy = original with { Id = Guid.NewGuid() };
    await reopened.SaveAsync(copy);
    Check((await store.ListAsync()).Count(x => x.Name == original.Name) == 2, "重名项目按独立 ID 保存");

    await Task.WhenAll(Enumerable.Range(1, 10)
        .Select(i => store.SaveAsync(original with { Name = $"第 {i} 版" })));
    var list = await reopened.ListAsync();
    Check(list.Count == 2 && list[0].Id == original.Id && list[0].Name == "第 10 版"
          && list[0].UpdatedAt >= list[1].UpdatedAt
          && (await reopened.LoadAsync(original.Id))?.Name == "第 10 版",
          "连续更新按调用顺序提交，列表按修改时间倒排");

    await reopened.DeleteAsync(original.Id);
    await reopened.DeleteAsync(original.Id);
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
    await pending.WaitAsync(TimeSpan.FromSeconds(10));
    Check((await store.LoadAsync(copy.Id))?.Name == "锁释放后保存", "解除写锁后提交并恢复");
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
