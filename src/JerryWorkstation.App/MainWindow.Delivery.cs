using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using JerryWorkstation.App.Services;
using JerryWorkstation.Core;
using static JerryWorkstation.App.Pages.Ui;

namespace JerryWorkstation.App;

public sealed partial class MainWindow
{
    private async Task<ProjectPlan?> PickDeliveryAsync(bool present)
    {
        var source = _plan.Snapshot();
        var design = source.Design!;
        var groups = design.AllGroups();
        if (groups.Length == 1) return Delivery.Create(source, DeliveryScope.Current);

        var modes = new RadioButtons { MaxColumns = 2 };
        AutomationProperties.SetName(modes, "交付范围");
        var options = new[] { DeliveryScope.Comparison, DeliveryScope.Current, DeliveryScope.Custom, DeliveryScope.All };
        foreach (var title in new[] { "当前对比", "当前方案", "自定义", "全部方案" })
            modes.Items.Add(title);

        var custom = Stack(2);
        var selected = new List<string>();
        var badge = Txt("", 13, Aqua, true);
        var preview = Txt("", 14, White, true);
        var description = Txt("", 12, Muted);
        var summary = Card(Stack(6, badge, preview, description), 15, 15, 0xffeef6ff);
        var note = "包含项目名称、需求和业务说明。";
        if (!present && _settings.IncludeEmail && !string.IsNullOrWhiteSpace(_settings.Email))
            note += "报告文末将附上联系人邮箱。";
        var body = Stack(12, modes, custom, summary, Txt(note, 12, Muted));
        body.MinWidth = 338;
        var dialog = Dialog(present ? "演示范围" : "Markdown 导出范围", Scroll(body));
        dialog.PrimaryButtonText = present ? "开始演示" : "导出 Markdown";
        dialog.CloseButtonText = "取消";
        dialog.DefaultButton = ContentDialogButton.Primary;
        DeliveryScope Scope() => options[Math.Max(0, modes.SelectedIndex)];
        void Preview()
        {
            var scope = Scope();
            custom.Visibility = scope == DeliveryScope.Custom ? Visibility.Visible : Visibility.Collapsed;
            if (scope == DeliveryScope.Custom && selected.Count == 0)
            {
                badge.Text = "请选择分组";
                preview.Text = "按勾选顺序排列";
                description.Text = "仅包含选中的分组。";
                dialog.IsPrimaryButtonEnabled = false;
                return;
            }
            var projected = Delivery.Create(source, scope, selected).Design!;
            var visible = projected.AllGroups();
            int total = projected.TotalComponents();
            badge.Text = $"{visible.Length} 个分组   ·   {total} 个组件";
            preview.Text = string.Join("  /  ", visible.Select(g => g.Name));
            var (left, right) = projected.Comparison();
            description.Text = right is null ? "仅展示此方案，不生成对比。" : $"对比顺序   {left.Name}  →  {right.Name}";
            if (total == 0 && !present) description.Text = "所选方案为空，请选择有组件的分组。";
            dialog.IsPrimaryButtonEnabled = present || total > 0;
        }
        custom.Children.Add(Txt("按勾选顺序排列", 12, Muted));
        foreach (var group in groups)
        {
            var item = new CheckBox { Content = $"{group.Name}  ·  {group.Board.Nodes.Length} 项" };
            item.Checked += (_, _) => { selected.Add(group.Id); Preview(); };
            item.Unchecked += (_, _) => { selected.Remove(group.Id); Preview(); };
            custom.Children.Add(item);
        }
        modes.SelectionChanged += (_, _) => Preview();
        modes.SelectedIndex = 0;
        Preview();
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return null;
        return Delivery.Create(source, Scope(), selected);
    }
}
