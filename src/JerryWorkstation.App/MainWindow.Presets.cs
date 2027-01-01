using JerryWorkstation.App.Controls;
using JerryWorkstation.App.Pages;
using JerryWorkstation.Core;
using Microsoft.UI.Xaml.Controls;

namespace JerryWorkstation.App;

public sealed partial class MainWindow
{
    internal async void PreviewPresets() => await RunCommand(PreviewPresetsAsync);

    private async Task PreviewPresetsAsync()
    {
        var preview = new PresetPreview(Design);
        var dialog = Dialog(Loc.Pick("预制效果", "Stack preview"), preview);
        dialog.CloseButtonText = Loc.Pick("取消", "Cancel");
        void RefreshAction()
        {
            dialog.PrimaryButtonText = preview.Preset.Existing == null
                ? Loc.Pick("创建方案副本", "Create new group")
                : Loc.Pick("查看已有方案", "Open existing group");
            dialog.IsPrimaryButtonEnabled = preview.Preset.CanApply;
        }
        preview.Changed += RefreshAction;
        RefreshAction();
        // Enter should not add a group by accident.
        dialog.DefaultButton = ContentDialogButton.None;
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
        var preset = preview.Preset;
        var next = preset.Apply(Design);
        if (next.ActiveGroup().Id != Design.ActiveGroup().Id)
            ChangeDesign(next, preset.Existing == null
                ? Loc.Pick("已创建可编辑副本，原分组保持不变", "Editable copy created. The original group is intact.")
                : Loc.Pick("已打开相同的方案", "Opened matching design"));
        Go(Section.Canvas, true);
    }
}
