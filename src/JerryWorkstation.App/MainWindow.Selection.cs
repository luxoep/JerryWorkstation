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
        var current = isNew ? Studio.New("新建项目") : _plan;
        var name = new TextBox { Header = "项目名称", Text = current.Name, MaxLength = 100 };
        var users = new NumberBox { Header = "预计使用人数", Value = current.Users, Minimum = 1, Maximum = 10000000, SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline };
        CheckBox Flag(string text, bool value) => new() { Content = text, IsChecked = value };
        var intranet = Flag("仅限内网访问",current.Intranet);
        var server = Flag("已有 Windows Server",current.WindowsServer);
        var mobile = Flag("手机访问",current.Mobile);
        var offline = Flag("离线操作",current.Offline);
        var live = Flag("实时更新",current.Realtime);
        var notes = new TextBox { Header = "业务说明", Text = current.Notes, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, Height = 86, MaxLength = 4000 };
        var form = Stack(12, name, users, Columns(10,(-1,Stack(1,intranet,mobile,live)),(-1,Stack(1,server,offline))),notes);
        form.MinWidth = 380;
        var d = Dialog(isNew ? "新建项目" : "项目需求",Scroll(form));
        d.PrimaryButtonText = isNew ? "创建" : "应用";
        d.CloseButtonText = "取消";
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
            SetStatus("项目需求已更新");
            _pages[_section].Display();
            return;
        }
        MarkEdited();
        SetStatus("已创建项目");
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
            Txt("适用方向", 12, Muted, true), Txt(info.Direction, 15, White, true),
            Txt("知识指引", 12, Muted, true), Txt(info.Guidance, 13.5), Link(info));
        var reason = Studio.Candidates(_plan).FirstOrDefault(x => x.Info.Id == id).Reason;
        if (!string.IsNullOrWhiteSpace(reason)) body.Children.Add(Txt("工作台建议 · " + reason, 13, Aqua));
        using var tokenSource = new CancellationTokenSource();
        if (info.Url.Length > 0)
        {
            var check = ActionButton("在线核对出处", () => { }, "\uE72C");
            var status = Txt("按需核对笔记标题和两处正文，不上传项目。", 12, Muted);
            check.Click += async (_, _) =>
            {
                check.IsEnabled = false;
                status.Text = "正在核对 Jerry 开发笔记…";
                try
                {
                    var same = await ArticleVerifier.MatchesAsync(info.Id, tokenSource.Token);
                    status.Text = same ? "已核对标题与正文  ·  " + string.Join("、", ArticleVerifier.Evidence[info.Id])
                        : "网站内容或链接有变化，请打开原文确认。";
                }
                catch (OperationCanceledException) { status.Text = "核对超时，可继续查阅离线指引。"; }
                catch (Exception) { status.Text = "暂时无法核对，请稍后重试。离线指引仍可使用。"; }
                finally { check.IsEnabled = true; }
            };
            body.Children.Add(check);
            body.Children.Add(status);
        }
        if (node != null) body.Children.Add(Txt($"{group.Name} · 部署位置 · {node.Location}", 12, Muted));
        var dialog = Dialog(info.Name, Scroll(body));
        if (node == null && info.Url.Length > 0) dialog.PrimaryButtonText = "加入 " + group.Name;
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            ChangeDesign(Design.CopyItemToGroup(id, group.Id), $"{info.Name} 已加入「{group.Name}」");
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
            ApplyRemovedBoard(group.Id, group.Name, Studio.Remove(group.Board, id), "已移除 " + Studio.Info(id).Name);
            return;
        }
        await RunCommand(async () =>
        {
            var dialog = Dialog("移除 " + Studio.Info(id).Name + "？", $"将一并删除「{group.Name}」中与它相连的 {edges} 条连线。其他分组不受影响。");
            dialog.PrimaryButtonText = "移除组件";
            dialog.CloseButtonText = "取消";
            if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            var latest = Design.FindGroup(groupId);
            if (latest is null || !latest.Board.Has(id)) return;
            ApplyRemovedBoard(latest.Id, latest.Name, Studio.Remove(latest.Board, id), $"已从「{latest.Name}」移除组件和关联连线");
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
        var dialog = Dialog($"复制到「{target.Name}」？", $"「{target.Name}」的组件、连线和位置将替换为「{source.Name}」的独立副本。");
        dialog.PrimaryButtonText = "确认复制";
        dialog.CloseButtonText = "取消";
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        ChangeDesign(Design.CopyGroupAcross(source.Id, target.Id), $"已将「{source.Name}」复制到「{target.Name}」");
    });
}
