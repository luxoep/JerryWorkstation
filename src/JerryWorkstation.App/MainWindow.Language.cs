using JerryWorkstation.App.Controls;
using JerryWorkstation.App.Pages;
using JerryWorkstation.App.Services;
using JerryWorkstation.Core;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace JerryWorkstation.App;

public sealed partial class MainWindow
{
    private CanvasHistory? _canvasHistory;
    private (int Filter, string Query)? _catalogState;
    private (int Group, int Selected) _treeState;

    private async Task SavePreferencesAsync(Preferences next)
    {
        await next.SaveAsync();
        _settings = next;
        if (next.Language != Loc.Language) ApplyLanguage(next.Language);
        ApplyAppearance();
    }

    // Recreate cached, language-specific controls, keeping the project, revision, draft,
    // canvas history and pending cart undo. Never reload the project on a language change.
    private void ApplyLanguage(string language)
    {
        if (_pages.GetValueOrDefault(Section.Library) is LibraryPage library) _catalogState = library.BrowseState;
        if (_pages.GetValueOrDefault(Section.Home) is HomePage home) _treeState = home.BrowseState;
        Loc.SetLanguage(language);
        TranslateShell();
        var titles = Tabs();
        for (int i = 0; i < titles.Length; i++)
        {
            _tabs[i].Text.Text = titles[i].Title;
            AutomationProperties.SetName(_tabs[i].Button, titles[i].Title);
        }
        _lastActiveTab = _exitingSection = null;
        ++_navGen;
        foreach (var page in _pages.Values) page.Deactivate();
        Workspace.Children.Clear();
        _pages.Clear();
        _presentation = null;
        PresentationHost.Children.Clear();
        GlobalCartHost.Children.Clear();
        _globalCart = new GlobalCartPane(this, _globalCart) { HorizontalAlignment = Microsoft.UI.Xaml.HorizontalAlignment.Left };
        _globalCart.SetCompact(Root.ActualWidth < 1210);
        GlobalCartHost.Children.Add(_globalCart);
        ApplyCartVisibility();
        if (!_ready) return;
        Go(_section, true);
        SetStatus(Loc.Pick("偏好设置已保存", "Preferences saved"));
    }

    private void TranslateShell()
    {
        Root.Language = Loc.Language;
        ExportText.Text = Root.ActualWidth < 1210 ? Loc.Pick("导出", "Export") : Loc.Pick("导出 Markdown", "Export Markdown");
        ToolTipService.SetToolTip(EditProject, Loc.Pick("编辑项目名称与需求", "Edit project details"));
        AutomationProperties.SetName(PresentButton, Loc.Pick("演示模式", "Present"));
        ToolTipService.SetToolTip(PresentButton, Loc.Pick("面向观众的只读演示模式  F5", "Read-only presentation  F5"));
        PresentCaption.Text = Loc.Pick("演示", "Present");
        ToolTipService.SetToolTip(NewClickButton, Loc.Pick("新建项目  Ctrl+N", "New project  Ctrl+N"));
        AutomationProperties.SetName(NewClickButton, Loc.Pick("新建项目", "New project"));
        ToolTipService.SetToolTip(OpenClickButton, Loc.Pick("打开项目  Ctrl+O", "Open project  Ctrl+O"));
        AutomationProperties.SetName(OpenClickButton, Loc.Pick("打开项目", "Open project"));
        ToolTipService.SetToolTip(RecoveryButton, Loc.Pick("恢复草稿或历史版本", "Drafts and history"));
        AutomationProperties.SetName(RecoveryButton, Loc.Pick("恢复草稿或历史版本", "Drafts and history"));
        ToolTipService.SetToolTip(SaveClickButton, Loc.Pick("保存项目  Ctrl+S", "Save project  Ctrl+S"));
        AutomationProperties.SetName(SaveClickButton, Loc.Pick("保存项目", "Save project"));
        ToolTipService.SetToolTip(SettingsClickButton, Loc.Pick("偏好设置", "Preferences"));
        AutomationProperties.SetName(SettingsClickButton, Loc.Pick("偏好设置", "Preferences"));
        ToolTipService.SetToolTip(CartToggle, Loc.Pick("展开或收起全局购物车", "Expand or collapse cart"));
        AutomationProperties.SetName(CartToggle, Loc.Pick("全局购物车", "Project cart"));
        ToolTipService.SetToolTip(ExportButton, Loc.Pick("导出 Markdown  Ctrl+E", "Export Markdown  Ctrl+E"));
        AutomationProperties.SetName(ExportButton, Loc.Pick("导出 Markdown", "Export Markdown"));
        NotesLink.Content = Loc.Pick("Jerry 开发笔记  ↗", "Jerry’s notes  ↗");
    }
}
