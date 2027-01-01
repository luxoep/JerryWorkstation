using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using JerryWorkstation.Core;
using JerryWorkstation.App.Pages;
using JerryWorkstation.App.Services;
using JerryWorkstation.App.Controls;

namespace JerryWorkstation.App;

// Compiled into the Debug target only. Uses the real editor, timer, navigation and presentation.
public sealed partial class MainWindow
{
    private async Task RunWindowRegressionAsync(string? startupError)
    {
        string root = Preferences.Home;
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("JERRY_WORKSTATION_HOME")) ||
            !File.Exists(Path.Combine(root, "regression.sandbox")))
        {
            _closing = true;
            Close();
            return;
        }
        var output = new List<string>();
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
            output.Add("PASS  " + label);
        }
        static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(owner)!;

        try
        {
            Check(startupError == null && _ready && !_dirty && !_stored, startupError ?? "Fresh workspace");
            await Task.Delay(450);
            Check(Root.ActualTheme == ElementTheme.Light && Toolbar.ActualWidth > 0 && DockRow.ActualHeight > 0,
                "Light theme and visible controls");
            await File.WriteAllTextAsync(Path.Combine(root, "window.ready"), Environment.ProcessId.ToString());
            Check(Loc.Language == Loc.Chinese && _tabs[1].Text.Text == "技术选型", "Chinese default");
            var initial = Design;
            var starter = new PresetPreview(initial);
            Check(starter.Preset.IsExample && starter.Preset.NewLinks == 2 && ReferenceEquals(initial, Design),
                "Starter preview leaves the empty cart untouched");
            ChangeDesign(starter.Preset.Apply(Design), "Preview");
            var unsaved = _plan;
            Go(Section.Library);
            await Task.Delay(350);
            await SavePreferencesAsync(_settings with { Language = Loc.EnglishUS });
            await Task.Delay(420);
            Check(_dirty && ReferenceEquals(unsaved, _plan) && Loc.English && _tabs[1].Text.Text == "Catalog"
                && _section == Section.Library && (await Preferences.LoadAsync()).Language == Loc.EnglishUS,
                "English saved and active without losing unsaved work");
            var library = _pages[Section.Library];
            var categories = Field<Dictionary<string, Button>>(library, "_categories");
            Check(categories.Count == 10 && categories.Values.All(b => b.ActualWidth > 0) &&
                categories.Keys.Contains("Frontend") && categories.Keys.Contains("API"), "Ten visible English filters");
            var originalSize = AppWindow.Size;
            double scale = Root.XamlRoot.RasterizationScale;
            AppWindow.Resize(new Windows.Graphics.SizeInt32((int)(1020 * scale), (int)(680 * scale)));
            await Task.Delay(450);
            Check(Workspace.ActualWidth < 950 && Field<Grid>(library, "_filters").RowDefinitions.Count == 2
                && categories.Values.All(b => b.ActualWidth > 0 && !((TextBlock)b.Content).IsTextTrimmed)
                && _tabs.All(t => !t.Text.IsTextTrimmed),
                $"Narrow English window · {Root.ActualWidth:0} × {Root.ActualHeight:0} · two rows, no clipped filters or tabs");
            var search = Field<TextBox>(library, "_search");
            search.Text = "前端 react";
            Check(Field<ComponentInfo[]>(library, "_results").Any(i => i.Id == "react"), "Chinese search in English catalog");
            var preview = new PresetPreview(Design);
            Check(preview.Preset.Existing?.Id == Design.ActiveGroup().Id, "Existing preview recognized");
            var checkDialog = Dialog("Stack preview", preview);
            var open = checkDialog.ShowAsync();
            await Task.Delay(450);
            Check(preview.ActualWidth > 0 && Field<Border>(preview, "_graphic").ActualHeight > 0,
                "Preset diagram visible inside WinUI dialog");
            checkDialog.Hide();
            await open;
            foreach (var section in Enum.GetValues<Section>())
            {
                Go(section, true);
                await Task.Delay(130);
                Check(_section == section && _pages[section].ActualWidth > 0, $"English {section}");
            }
            ShowPresentation(Delivery.Create(_plan, DeliveryScope.Current));
            await Task.Delay(370);
            Check(IsPresenting && Field<TextBlock>(_presentation!, "_flowLabel").Text == "Data flow", "English slides");
            ClosePresentation();
            await Task.Delay(420);
            await SavePreferencesAsync(_settings with { Language = Loc.Chinese });
            Check(!Loc.English && _tabs[1].Text.Text == "技术选型" && ReferenceEquals(unsaved, _plan) && _dirty,
                "Back to Chinese without changing project or dirty state");
            Go(Section.Library, true);
            await Task.Delay(250);
            Check(Field<TextBox>(_pages[Section.Library], "_search").Text == "前端 react", "Search survives language switch");
            AppWindow.Resize(originalSize);
            await DiscardCurrentDraftAsync();
            var max = Studio.New("分组与交付验证");
            var d = max.Design!.RenameGroup("g1", "方案 A");
            var board = Studio.Add(Studio.Add(DesignBoard.Empty, "react"), "aspnet");
            board = Studio.Connect(Studio.Assign(board, "react", "客户端"), "react", "aspnet", "**API**");
            d = d.WithActive(board).DuplicateGroup("g1", "内部草稿 B");
            for (int i = 3; i <= 12; i++) d = d.DuplicateGroup("g1", $"候选方案 {i} · 生产环境服务与数据访问");
            var ids = d.AllGroups().Select(g => g.Id).ToArray();
            d = d.SelectGroup(ids[1]).WithActive(Studio.Add(DesignBoard.Empty, "sqlite"))
                .SelectGroup(ids[11]).SelectComparison(ids[2], true).SelectComparison(ids[0], false);
            ShowPlan(max with { Design = d }, false);
            await Task.Delay(250);
            var add = Field<Button>(_globalCart, "_addGroupBtn");
            var duplicate = Field<MenuFlyoutItem>(_globalCart, "_duplicateItem");
            Check(!add.IsEnabled && !duplicate.IsEnabled, "Both creation controls disabled at 12 groups");
            ChangeDesign(d.RemoveGroup(ids[11]), "11");
            Check(add.IsEnabled && duplicate.IsEnabled, "Creation restored at 11 groups");
            ChangeDesign(d, "12");
            await Task.Delay(2350);
            await _draftWrite;
            Check((await _store.ListRecoveryAsync()).Any(e => e.IsDraft && e.IsCurrentSession), "Timed draft");
            Check(await SaveCurrent() && !_dirty && _plan.Revision > 0, "Manual save and revision");
            ChangeDesign(d.SelectGroup(ids[0]), "切换分组");
            Check(await SaveCurrent() && (await _store.ListRecoveryAsync()).Count(e => !e.IsDraft) == 1,
                "Second save created a recovery version");
            var original = _plan;
            foreach (var section in Enum.GetValues<Section>())
            {
                Go(section);
                await Task.Delay(365);
                Check(_section == section && Workspace.ActualWidth > 0, $"Navigation {section}");
            }
            ShowPresentation(Delivery.Create(_plan, DeliveryScope.Comparison));
            await Task.Delay(425);
            var deck = _presentation!;
            var snapshot = Field<ProjectPlan>(deck, "_snapshot");
            Check(IsPresenting && Editor.Visibility == Visibility.Collapsed && snapshot.Design!.AllGroups()
                .Select(g => g.Id).SequenceEqual([ids[2], ids[0]]), "Frozen comparison scope C/A, no B draft");
            bool commandRan = false;
            await RunCommand(() => { commandRan = true; return Task.CompletedTask; });
            ChangeDesign(d, "Should be blocked");
            Go(Section.Home);
            Check(!commandRan && ReferenceEquals(original, _plan) && _section == Section.Topology,
                "No commands, design mutation or navigation under presentation");
            ClosePresentation();
            await Task.Delay(450);
            Check(!IsPresenting && Editor.Visibility == Visibility.Visible, "Editor resumes on exit");
            ShowPresentation(Delivery.Create(_plan, DeliveryScope.All));
            await Task.Delay(350);
            var slides = Field<System.Collections.ICollection>(deck, "_slides");
            Check(slides.Count == 26, "12 groups yield 26 slides");
            var step = deck.GetType().GetMethod("Step", BindingFlags.Instance | BindingFlags.NonPublic)!;
            for (int i = 1; i < slides.Count; i++)
            {
                step.Invoke(deck, [1]);
                await Task.Delay(55);
            }
            await Task.Delay(300);
            Check(Field<int>(deck, "_index") == 25, "All slides reachable");
            ClosePresentation();
            await Task.Delay(440);
            _settings = _settings with { Glass = false, Motion = false };
            ApplyAppearance();
            Check(Dock.Background is not AcrylicBrush && !Visuals.Enabled, "Opaque and motion-free fallback");
            _settings = new();
            ApplyAppearance();
            Check(ReferenceEquals(original, _plan) && !_dirty, "Presentation never mutated the editor");
        }
        catch (Exception ex) { output.Add("FAIL  " + ex); }
        finally
        {
            await File.WriteAllLinesAsync(Path.Combine(root, "window-check.txt"), output);
            _closing = true;
            Close();
        }
    }
}
