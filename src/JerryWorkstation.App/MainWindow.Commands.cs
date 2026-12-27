using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using JerryWorkstation.App.Services;
using JerryWorkstation.Core;
using JerryWorkstation.Storage;
using Windows.System;

namespace JerryWorkstation.App;

public sealed partial class MainWindow
{
    private ContentDialog Dialog(string heading, object body)
    {
        var dialog = new ContentDialog
        {
            XamlRoot = Root.XamlRoot, RequestedTheme = ElementTheme.Light, Title = heading, Content = body,
            CloseButtonText = "关闭", DefaultButton = ContentDialogButton.Close
        };
        dialog.Opened += (s, _) =>
        {
            if (s.Content is UIElement el) Visuals.ZoomReveal(el, 0.97f, 0f, 8f, 240);
        };
        return dialog;
    }

    private ScrollViewer Scroll(UIElement body) => new()
    {
        Content = body, MaxHeight = Math.Max(180, Math.Min(Root.ActualHeight - 250, 465)),
        Padding = new Thickness(0, 0, 14, 0)
    };

    private async Task Notice(string title, string message) => await Dialog(title, message).ShowAsync();

    internal async Task RunCommand(Func<Task> execute)
    {
        if (_busy || !_ready || IsPresenting) return;
        var previousFocus = Microsoft.UI.Xaml.Input.FocusManager.GetFocusedElement(Root.XamlRoot) as Control;
        _busy = true;
        Editor.IsHitTestVisible = false;
        try { await execute(); }
        catch (Exception ex) { await Notice("操作未完成", ex.Message); }
        finally
        {
            _busy = false;
            Editor.IsHitTestVisible = true;
            // Dialogs can return focus to an item replaced by a project change.
            // Put keyboard focus back in the editor once hit testing is enabled.
            if (!_closing && !IsPresenting &&
                (previousFocus == null || previousFocus.XamlRoot != Root.XamlRoot || !previousFocus.Focus(FocusState.Programmatic)))
                EditProject.Focus(FocusState.Programmatic);
        }
    }

    private async Task<bool> SaveCurrent()
    {
        var snapshot = _plan;
        if (string.IsNullOrWhiteSpace(snapshot.Name))
        {
            await Notice("缺少项目名称", "请在项目需求中填写名称。");
            return false;
        }
        await PauseDraftAsync();
        try
        {
            await _store.InitializeAsync();
            long revision;
            try { revision = await _store.SaveAsync(snapshot); }
            catch (ProjectConflictException)
            {
                return await SaveConflictCopyAsync(snapshot);
            }
            var unchanged = ReferenceEquals(snapshot, _plan);
            if (_plan.Id != snapshot.Id) return false;
            _plan = _plan with { Revision = revision };
            _stored = true;
            if (!unchanged) return false;
            _dirty = false;
            SetStatus($"已保存到本机   ·   {DateTime.Now:HH:mm:ss}");
            return true;
        }
        finally { if (_dirty) MarkEdited(); }
    }

    private async Task<bool> CanLeave()
    {
        if (!_dirty) return true;
        var dialog = Dialog("保存当前更改？", $"「{_plan.Name}」的更改尚未写入本地数据库。");
        dialog.PrimaryButtonText = "保存";
        dialog.SecondaryButtonText = "放弃更改";
        dialog.CloseButtonText = "取消";
        dialog.DefaultButton = ContentDialogButton.Primary;
        return await dialog.ShowAsync() switch
        {
            ContentDialogResult.Primary => await SaveCurrent(),
            ContentDialogResult.Secondary => true,
            _ => false
        };
    }

    private async void WindowClosing(AppWindow sender, AppWindowClosingEventArgs e)
    {
        if (_closing || (!_busy && !_dirty)) return;
        e.Cancel = true;
        if (IsPresenting) { ClosePresentation(); return; }
        if (_busy) return;
        await RunCommand(async () =>
        {
            if (!await CanLeave()) return;
            if (_dirty)
            {
                try { await DiscardCurrentDraftAsync(); }
                catch (Exception)
                {
                    var warning = Dialog("无法清理草稿", "恢复存储不可用。退出会放弃未保存的更改，本机可能保留之前的草稿。");
                    warning.PrimaryButtonText = "放弃更改并退出";
                    warning.CloseButtonText = "返回编辑";
                    if (await warning.ShowAsync() != ContentDialogResult.Primary) return;
                }
            }
            _closing = true;
            DispatcherQueue.TryEnqueue(Close);
        });
    }

    private async void NewClick(object sender, RoutedEventArgs e) => await RunCommand(async () =>
    {
        if (!await CanLeave()) return;
        await EditDetailsAsync(true);
    });

    private async void SaveClick(object sender, RoutedEventArgs e) =>
        await RunCommand(async () => { await SaveCurrent(); });

    private async void OpenClick(object sender, RoutedEventArgs e) => await RunCommand(async () =>
    {
        var projects = await _store.ListAsync();
        if (projects.Count == 0)
        {
            await Notice("本地项目", "还没有保存过项目。点击“保存”后即可在这里重新打开。");
            return;
        }
        var list = new ListView { MaxHeight = Math.Min(400, Root.ActualHeight * .5), MinWidth = 360 };
        foreach (var project in projects)
        {
            var text = new StackPanel { Spacing = 3, Margin = new Thickness(0, 5, 0, 5) };
            text.Children.Add(new TextBlock { Text = project.Name, TextTrimming = TextTrimming.CharacterEllipsis });
            text.Children.Add(new TextBlock
            {
                Text = $"{project.UpdatedAt.LocalDateTime:yyyy-MM-dd HH:mm:ss}  ·  {project.Id.ToString("N")[..8]}",
                FontSize = 12, Foreground = Visuals.Brush(0xff576984)
            });
            list.Items.Add(new ListViewItem { Content = text, Tag = project });
        }
        list.SelectedIndex = 0;
        var dialog = Dialog("打开本地项目", list);
        dialog.CloseButtonText = "取消";
        dialog.PrimaryButtonText = "打开";
        dialog.DefaultButton = ContentDialogButton.Primary;
        if (await dialog.ShowAsync() != ContentDialogResult.Primary || list.SelectedItem is not ListViewItem item) return;
        if (!await CanLeave()) return;
        var chosen = (ProjectSummary)item.Tag;
        var plan = await _store.LoadAsync(chosen.Id) ?? throw new InvalidDataException("项目已不存在。");
        await ReplacePlanAsync(Studio.Upgrade(plan), true);
    });

    private async void ExportClick(object sender, RoutedEventArgs e) => await RunCommand(async () =>
    {
        if (string.IsNullOrWhiteSpace(_plan.Name))
        {
            await Notice("缺少项目名称", "导出前请填写项目名称。");
            return;
        }
        if (Design.TotalComponents() == 0)
        {
            await Notice("购物车为空", "请先从首页或技术选型页加入组件。");
            return;
        }
        var snapshot = await PickDeliveryAsync(false);
        if (snapshot == null) return;
        var path = await MarkdownExporter.ExportAsync(snapshot, _settings.ExportFolder,
            _settings.IncludeEmail ? _settings.Email : null);
        var output = new StackPanel { Spacing = 10 };
        output.Children.Add(new Image
        {
            Width = 32, Height = 32, HorizontalAlignment = HorizontalAlignment.Left,
            Source = new Microsoft.UI.Xaml.Media.Imaging.SvgImageSource(new Uri("ms-appx:///Assets/Icons/Export.svg"))
        });
        output.Children.Add(new TextBlock { Text = path, TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true });
        output.Children.Add(new TextBlock
        {
            Text = _settings.IncludeEmail ? "已附上联系人邮箱。" : "未附上联系人邮箱。",
            Foreground = Visuals.Brush(0xff53647a)
        });
        var dialog = Dialog("已导出 Markdown", output);
        dialog.PrimaryButtonText = "打开所在文件夹";
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
        {
            var folder = await Windows.Storage.StorageFolder.GetFolderFromPathAsync(Path.GetDirectoryName(path)!);
            await Launcher.LaunchFolderAsync(folder);
        }
    });

    private async void SettingsClick(object sender, RoutedEventArgs e) => await RunCommand(async () =>
    {
        var content = new StackPanel { MinWidth = 370, Spacing = 12 };
        var path = new TextBox { Header = "Markdown 导出目录", Text = _settings.ExportFolder, TextWrapping = TextWrapping.Wrap };
        var email = new TextBox { Header = "联系人邮箱（仅保存在本机）", Text = _settings.Email, MaxLength = 254 };
        var include = new CheckBox { Content = "在文末「联系作者」中附上邮箱", IsChecked = _settings.IncludeEmail };
        var glass = new CheckBox { Content = "使用亚克力毛玻璃", IsChecked = _settings.Glass };
        var motion = new CheckBox { Content = "启用选型过渡动画", IsChecked = _settings.Motion };
        var error = new TextBlock { Foreground = Visuals.Brush(0xffa82723), TextWrapping = TextWrapping.Wrap };
        foreach (var field in new Control[] { path, email, include, glass, motion }) content.Children.Add(field);
        content.Children.Add(new TextBlock
        {
            Text = "透明效果和动画同时遵循 Windows 的辅助功能设置。",
            FontSize = 12, TextWrapping = TextWrapping.Wrap, Foreground = Visuals.Brush(0xff576984)
        });
        content.Children.Add(error);
        if (System.Net.Mail.MailAddress.TryCreate(_settings.Email, out var contact) && contact.Address == _settings.Email)
            content.Children.Add(new HyperlinkButton { Content = "联系作者  ·  " + contact.Address,
                NavigateUri = new Uri("mailto:" + Uri.EscapeDataString(contact.Address).Replace("%40","@")), Padding = new Thickness(0,5,0,5) });
        var shortcutStatus = new TextBlock
        {
            FontSize = 12, TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed
        };
        var syncShortcuts = Pages.Ui.ActionButton("创建或修复桌面快捷方式", () =>
        {
            try
            {
                ShortcutService.EnsureShortcuts(overwriteExisting: true);
                shortcutStatus.Foreground = Visuals.Brush(0xff00877cu);
                shortcutStatus.Text = "桌面快捷方式已更新。开始菜单入口由 Windows 管理。";
                shortcutStatus.Visibility = Visibility.Visible;
                SetStatus("已更新桌面快捷方式");
            }
            catch (Exception ex)
            {
                shortcutStatus.Foreground = Visuals.Brush(0xffa82723u);
                shortcutStatus.Text = "快捷方式同步失败：" + ex.Message;
                shortcutStatus.Visibility = Visibility.Visible;
            }
        }, "\uE895");
        syncShortcuts.HorizontalAlignment = HorizontalAlignment.Left;
        if (ShortcutService.IsPackaged) content.Children.Add(syncShortcuts);
        content.Children.Add(shortcutStatus);
        content.Children.Add(new TextBlock
        {
            Text = $"Jerry Workstation · Professional v{AppVersion}  ·  知识库 {Knowledge.All.Count} 项（luxoep.github.io）",
            FontSize = 11, TextWrapping = TextWrapping.Wrap, Foreground = Visuals.Brush(0xff6b7d97),
            Margin = new Thickness(0, 4, 0, 0)
        });
        var dialog = Dialog("偏好设置", Scroll(content));
        dialog.PrimaryButtonText = "保存设置";
        dialog.CloseButtonText = "取消";
        dialog.PrimaryButtonClick += (_, args) =>
        {
            if (!Path.IsPathFullyQualified(path.Text.Trim()))
                error.Text = "请输入导出目录的完整路径。";
            else if ((include.IsChecked == true || email.Text.Trim().Length > 0) &&
                     (!System.Net.Mail.MailAddress.TryCreate(email.Text.Trim(), out var address) || address.Address != email.Text.Trim()))
                error.Text = "请检查邮箱格式。";
            else return;
            args.Cancel = true;
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        var next = new Preferences
        {
            Email = email.Text.Trim(), IncludeEmail = include.IsChecked == true, ExportFolder = path.Text.Trim(),
            Glass = glass.IsChecked == true, Motion = motion.IsChecked == true
        };
        await next.SaveAsync();
        _settings = next;
        ApplyAppearance();
        Visuals.Reveal(Workspace);
    });

    internal void SyncShortcutsFromShell()
    {
        if (IsPresenting || _busy || !_ready) return;
        try
        {
            ShortcutService.EnsureShortcuts(overwriteExisting: true);
            SetStatus("已更新桌面快捷方式");
        }
        catch (Exception ex)
        {
            SetStatus("快捷方式同步失败：" + ex.Message);
        }
    }
}
