using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using JerryWorkstation.App.Services;
using JerryWorkstation.Core;
using JerryWorkstation.Storage;
using static JerryWorkstation.App.Pages.Ui;

namespace JerryWorkstation.App;

public sealed partial class MainWindow
{
    private DispatcherQueueTimer? _draftTimer;
    private Task _draftWrite = Task.CompletedTask;

    private void MarkEdited()
    {
        _dirty = true;
        if (_isBenchmark || _closing) return;
        if (_draftTimer is null)
        {
            _draftTimer = DispatcherQueue.CreateTimer();
            _draftTimer.Interval = TimeSpan.FromSeconds(2);
            _draftTimer.IsRepeating = false;
            _draftTimer.Tick += (timer, _) =>
            {
                if (!_dirty || _closing) return;
                if (!_draftWrite.IsCompleted) { timer.Start(); return; }
                _draftWrite = WriteDraftAsync(_plan);
            };
        }
        // Coalesce edits, but don't postpone recovery forever during continuous input.
        if (!_draftTimer.IsRunning) _draftTimer.Start();
    }

    private async Task WriteDraftAsync(ProjectPlan plan)
    {
        try { await _store.SaveDraftAsync(plan); }
        catch (Exception)
        {
            if (_dirty && plan.Id == _plan.Id && !_closing)
                SetStatus(Loc.Pick("草稿暂未写入，请手动保存并检查本机存储", "Draft not saved. Save manually and check local storage."));
        }
    }

    private async Task PauseDraftAsync()
    {
        _draftTimer?.Stop();
        await _draftWrite;
    }

    private async Task DiscardCurrentDraftAsync()
    {
        await PauseDraftAsync();
        try { await _store.DiscardDraftAsync(_plan.Id); }
        catch { MarkEdited(); throw; }
    }

    private async Task ReplacePlanAsync(ProjectPlan incoming, bool stored)
    {
        // Only discard after the replacement has loaded or the new-project form was accepted.
        if (_dirty) await DiscardCurrentDraftAsync();
        ShowPlan(incoming, stored);
    }

    private async Task<bool> SaveConflictCopyAsync(ProjectPlan snapshot)
    {
        var dialog = Dialog(Loc.Pick("项目已被修改或删除", "Project changed or deleted"), Txt(
            Loc.Pick("当前修改仍在编辑器中。另存副本会生成独立项目，保留本机已有版本。", "Your edits are still here. Save a copy to keep both versions."), 14));
        dialog.PrimaryButtonText = Loc.Pick("另存副本", "Save a copy");
        dialog.CloseButtonText = Loc.Pick("继续编辑", "Keep editing");
        if (await dialog.ShowAsync() != ContentDialogResult.Primary || !ReferenceEquals(snapshot, _plan))
            return false;
        var copy = snapshot with { Id = Guid.NewGuid(), Revision = 0, Name = CopyName(snapshot.Name, Loc.Pick(" · 副本", " · Copy")) };
        var revision = await _store.SaveAsync(copy);
        if (!ReferenceEquals(snapshot, _plan)) return false;
        await ReplacePlanAsync(copy with { Revision = revision }, true);
        SetStatus(Loc.Pick("修改已另存为独立副本", "Saved as a separate copy"));
        return true;
    }

    private async Task CheckRecoveryAsync()
    {
        var original = _plan;
        try
        {
            var entries = await _store.ListRecoveryAsync();
            int drafts = entries.Count(e => e.IsDraft && !e.IsCurrentSession);
            if (drafts > 0 && !_closing && ReferenceEquals(original, _plan))
            {
                RecoveryButton.Foreground = Visuals.Brush(Aqua);
                SetStatus((Loc.English ? $"Unsaved drafts · {drafts}. Open History to review them." : $"发现 {drafts} 份未保存草稿，点击上方历史记录按钮查看"));
            }
        }
        catch (Exception)
        {
            if (!_closing) SetStatus(Loc.Pick("恢复记录暂不可用，请检查本机存储", "Recovery unavailable. Check local storage."));
        }
    }

    private async void RecoveryClick(object sender, RoutedEventArgs e) =>
        await RunCommand(ShowRecoveryAsync);

    private async Task ShowRecoveryAsync()
    {
        var entries = await _store.ListRecoveryAsync();
        if (entries.Count == 0)
        {
            await Notice(Loc.Pick("恢复草稿或历史版本", "Drafts and history"), Loc.Pick("编辑时自动保留草稿。再次保存项目后，可在这里找回之前的版本。", "Drafts are saved while you edit. Save again to keep a previous version."));
            return;
        }
        var list = new ListView { MinWidth = 334, MaxHeight = Math.Clamp(Root.ActualHeight * .38, 144, 340) };
        foreach (var item in entries.OrderByDescending(e => e.IsDraft))
        {
            var kind = item.IsDraft ? (item.IsCurrentSession ? Loc.Pick("当前草稿", "Current draft") : Loc.Pick("未保存草稿", "Unsaved draft")) : Loc.Pick("历史版本", "Saved version");
            list.Items.Add(new ListViewItem
            {
                Tag = item,
                Content = Stack(3, Single(item.Name, 14, White, true),
                    Txt($"{kind}   ·   {item.UpdatedAt.LocalDateTime:yyyy-MM-dd HH:mm:ss}   ·   {item.ProjectId.ToString("N")[..8]}",
                        12, item.IsDraft ? Aqua : Muted))
            });
        }
        var body = Stack(12, Card(Txt(Loc.Pick("恢复时先核验数据，再以新项目打开。原项目和历史版本保持不变。", "Recovery opens a verified copy. Original projects and earlier versions stay intact."), 13, Aqua), 12, 12, 0xffeef6ff), list);
        var dialog = Dialog(Loc.Pick("恢复草稿或历史版本", "Drafts and history"), body);
        dialog.PrimaryButtonText = Loc.Pick("恢复为副本", "Restore a copy");
        dialog.SecondaryButtonText = Loc.Pick("删除草稿", "Delete draft");
        list.SelectionChanged += (_, _) =>
        {
            var entry = (list.SelectedItem as ListViewItem)?.Tag as RecoveryEntry;
            dialog.IsPrimaryButtonEnabled = entry != null;
            dialog.IsSecondaryButtonEnabled = entry is { IsDraft: true, IsCurrentSession: false };
        };
        list.SelectedIndex = 0;
        var choice = await dialog.ShowAsync();
        if (list.SelectedItem is not ListViewItem { Tag: RecoveryEntry selected }) return;
        if (choice == ContentDialogResult.Secondary && selected.IsDraft && !selected.IsCurrentSession)
        {
            var confirm = Dialog(Loc.Pick("删除这份草稿？", "Delete this draft?"), Txt((Loc.English ? $"The unsaved draft for {selected.Name} will be permanently deleted." : $"「{selected.Name}」的这份未保存草稿将被永久删除。"), 14));
            confirm.PrimaryButtonText = Loc.Pick("删除草稿", "Delete draft");
            confirm.CloseButtonText = Loc.Pick("取消", "Cancel");
            if (await confirm.ShowAsync() == ContentDialogResult.Primary)
            {
                await _store.DeleteRecoveryAsync(selected.Id);
                SetStatus(Loc.Pick("已删除所选草稿", "Draft deleted"));
            }
            return;
        }
        if (choice != ContentDialogResult.Primary) return;
        var recovered = Studio.Upgrade(await _store.RecoverAsCopyAsync(selected.Id));
        if (!await CanLeave()) return;
        await ReplacePlanAsync(recovered with { Name = CopyName(recovered.Name, Loc.Pick(" · 恢复副本", " · Recovered")) }, false);
        MarkEdited();
        SetStatus(Loc.Pick("已恢复为独立副本，请核对后保存", "Copy restored. Review and save it."));
    }

    private static string CopyName(string name, string suffix)
    {
        var end = Math.Min(name.Length, 100 - suffix.Length);
        if (end > 0 && char.IsHighSurrogate(name[end - 1])) end--;
        return name[..end] + suffix;
    }
}
