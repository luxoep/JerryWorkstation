using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using JerryWorkstation.Core;
using JerryWorkstation.App.Pages;
using static JerryWorkstation.App.Pages.Ui;

namespace JerryWorkstation.App;

public sealed partial class MainWindow
{
    private void ProjectClick(object sender, RoutedEventArgs e) => EditDetails();
    internal async void EditDetails() => await RunCommand(() => EditDetailsAsync(false));
    private async Task EditDetailsAsync(bool isNew)
    {
        var current = isNew ? Studio.New(Loc.Pick("新建项目", "New project")) : _plan;
        var name = new TextBox { Header = Loc.Pick("项目名称", "Project name"), Text = current.Name, MaxLength = 100 };
        var users = new NumberBox { Header = Loc.Pick("预计使用人数", "Expected users"), Value = current.Users, Minimum = 1, Maximum = 10000000, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline };
        CheckBox Flag(string text, bool value) => new() { Content = text, IsChecked = value };
        var intranet = Flag(Loc.Pick("仅限内网访问", "Intranet only"),current.Intranet);
        var server = Flag(Loc.Pick("已有 Windows Server", "Windows Server available"),current.WindowsServer);
        var mobile = Flag(Loc.Pick("手机访问", "Mobile access"),current.Mobile);
        var offline = Flag(Loc.Pick("离线操作", "Offline access"),current.Offline);
        var live = Flag(Loc.Pick("实时更新", "Live updates"),current.Realtime);
        var notes = new TextBox { Header = Loc.Pick("业务说明", "Business notes"), Text = current.Notes, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, Height = 86, MaxLength = 4000 };
        var form = Stack(12, name, users, Columns(10,(-1,Stack(1,intranet,mobile,live)),(-1,Stack(1,server,offline))),notes);
        form.MinWidth = 380;
        var d = Dialog(isNew ? Loc.Pick("新建项目", "New project") : Loc.Pick("项目需求", "Requirements"),Scroll(form));
        d.PrimaryButtonText = isNew ? Loc.Pick("创建", "Create") : Loc.Pick("应用", "Apply");
        d.CloseButtonText = Loc.Pick("取消", "Cancel");
        name.TextChanged += (_,_) => d.IsPrimaryButtonEnabled = !string.IsNullOrWhiteSpace(name.Text);
        d.Opened += (_,_) => { if (isNew) { name.Focus(FocusState.Programmatic); name.SelectAll(); } };
        if (await d.ShowAsync()!=ContentDialogResult.Primary) return;
        var updated = current with
        {
            Name = name.Text.Trim(), Notes = notes.Text, Users = Math.Clamp((int)Math.Round(users.Value),1,10000000),
            Intranet = intranet.IsChecked == true, WindowsServer = server.IsChecked == true,
            Offline = offline.IsChecked == true, Mobile = mobile.IsChecked == true, Realtime = live.IsChecked == true
        };
        if (isNew) await ReplacePlanAsync(updated, false);
        else
        {
            _plan = updated;
            MarkEdited();
            SetStatus(Loc.Pick("项目需求已更新", "Requirements updated"));
            _pages[_section].Display();
            return;
        }
        MarkEdited();
        SetStatus(Loc.Pick("已创建项目", "Project created"));
        _pages[_section].Display();
    }

    internal void Inspect(string id) => InspectIn(id, null);
    internal async void InspectIn(string id, string? groupId) => await RunCommand(async () =>
    {
        var info = Studio.Info(id);
        var group = groupId is null ? Design.ActiveGroup() : (Design.FindGroup(groupId) ?? Design.ActiveGroup());
        var board = group.Board;
        var node = board.Nodes.FirstOrDefault(n => n.Id == id);
        var body = Stack(12, Row(10, Mark(info, 34), Chip(info.Category, ColorOf(info.Icon))),
            Txt(Loc.Pick("适用方向", "Use case"), 12, Muted, true), Txt(info.Direction, 15, White, true),
            Txt(Loc.Pick("知识指引", "Technical notes"), 12, Muted, true), Txt(info.Guidance, 13.5), Link(info));
        var reason = Studio.Candidates(_plan).FirstOrDefault(x => x.Info.Id == id).Reason;
        if (!string.IsNullOrWhiteSpace(reason)) body.Children.Add(Txt(Loc.Pick("工作台建议 · ", "Suggestion · ") + reason, 13, Aqua));
        using var tokenSource = new CancellationTokenSource();
        if (info.Url.Length > 0)
        {
            var check = ActionButton(Loc.Pick("在线核对出处", "Verify source online"), () => { }, "\uE72C");
            var status = Txt(Loc.Pick("按需核对笔记标题和两处正文，不上传项目。", "Check the title and two excerpts. Project data stays on this device."), 12, Muted);
            check.Click += async (_, _) =>
            {
                check.IsEnabled = false;
                status.Text = Loc.Pick("正在核对 Jerry 开发笔记…", "Checking Jerry’s developer notes…");
                try
                {
                    var same = await ArticleVerifier.MatchesAsync(info.Id, tokenSource.Token);
                    status.Text = same ? Loc.Pick("已核对标题与正文  ·  ", "Title and excerpts verified  ·  ") + string.Join("、", ArticleVerifier.Evidence[info.Id])
                        : Loc.Pick("网站内容或链接有变化，请打开原文确认。", "The source has changed. Open the article to review it.");
                }
                catch (OperationCanceledException) { status.Text = Loc.Pick("核对超时，可继续查阅离线指引。", "Verification timed out. Offline notes are available."); }
                catch (Exception) { status.Text = Loc.Pick("暂时无法核对，请稍后重试。离线指引仍可使用。", "Unable to verify the source. Try again later or use offline notes."); }
                finally { check.IsEnabled = true; }
            };
            body.Children.Add(check);
            body.Children.Add(status);
        }
        if (node != null) body.Children.Add(Txt((Loc.English ? $"{group.Name} · Location · {Loc.Place(node.Location)}" : $"{group.Name} · 部署位置 · {Loc.Place(node.Location)}"), 12, Muted));
        var dialog = Dialog(info.Name, Scroll(body));
        if (node == null && info.Url.Length > 0) dialog.PrimaryButtonText = Loc.Pick("加入 ", "Add to ") + group.Name;
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            ChangeDesign(Design.CopyItemToGroup(id, group.Id), (Loc.English ? $"Added {info.Name} to {group.Name}" : $"{info.Name} 已加入「{group.Name}」"));
        tokenSource.Cancel();
    });

    internal void Remove(string id) => RemoveFromGroup(Design.ActiveGroup().Id, id);

    internal async void RemoveFromGroup(string groupId, string id)
    {
        var group = Design.FindGroup(groupId);
        if (group is null || !group.Board.Has(id)) return;
        int edges = group.Board.Edges.Count(e => e.From == id || e.To == id);
        if (edges == 0)
        {
            ApplyRemovedBoard(group.Id, group.Name, Studio.Remove(group.Board, id), Loc.Pick("已移除 ", "Removed ") + Studio.Info(id).Name);
            return;
        }
        await RunCommand(async () =>
        {
            var dialog = Dialog(Loc.Pick("移除 ", "Remove ") + Studio.Info(id).Name + Loc.Pick("？", "?"), (Loc.English ? $"This removes {edges} related links in {group.Name}. Other groups are unaffected." : $"将一并删除「{group.Name}」中与它相连的 {edges} 条连线。其他分组不受影响。"));
            dialog.PrimaryButtonText = Loc.Pick("移除组件", "Remove component");
            dialog.CloseButtonText = Loc.Pick("取消", "Cancel");
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            var latest = Design.FindGroup(groupId);
            if (latest is null || !latest.Board.Has(id)) return;
            ApplyRemovedBoard(latest.Id, latest.Name, Studio.Remove(latest.Board, id), (Loc.English ? $"Component and links removed from {latest.Name}" : $"已从「{latest.Name}」移除组件和关联连线"));
        });
    }

    private void ApplyRemovedBoard(string groupId, string groupName, DesignBoard nextBoard, string message)
    {
        var activeId = Design.ActiveGroup().Id;
        if (groupId == activeId)
        {
            ChangeBoard(nextBoard, message);
            return;
        }
        var nextDesign = Design.SelectGroup(groupId).WithActive(nextBoard).SelectGroup(activeId);
        ChangeDesign(nextDesign, message);
    }

    internal async void CopyGroupConfirm(string sourceId, string targetId) => await RunCommand(async () =>
    {
        var source = Design.FindGroup(sourceId);
        var target = Design.FindGroup(targetId);
        if (source is null || target is null || source.Id == target.Id) return;
        var dialog = Dialog((Loc.English ? $"Copy to {target.Name}?" : $"复制到「{target.Name}」？"), (Loc.English ? $"Replace the components, links and locations in {target.Name} with a separate copy of {source.Name}." : $"「{target.Name}」的组件、连线和位置将替换为「{source.Name}」的独立副本。"));
        dialog.PrimaryButtonText = Loc.Pick("确认复制", "Copy");
        dialog.CloseButtonText = Loc.Pick("取消", "Cancel");
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        ChangeDesign(Design.CopyGroupAcross(source.Id, target.Id), (Loc.English ? $"Copied {source.Name} to {target.Name}" : $"已将「{source.Name}」复制到「{target.Name}」"));
    });
}
