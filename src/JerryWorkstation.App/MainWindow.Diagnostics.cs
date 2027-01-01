using System.Diagnostics;
using System.Text.Json;
using Microsoft.UI.Xaml.Media;
using JerryWorkstation.App.Services;
using JerryWorkstation.Core;

namespace JerryWorkstation.App;

public sealed partial class MainWindow
{
    private int _animatedSwitches, _completedExits;
    // Opt-in, non-persistent rendering probe. Never subscribe to the frame event in normal use.
    private async Task RunBenchmarkAsync()
    {
        _busy = true;
        Root.IsHitTestVisible = false;
        SetStatus(Loc.Pick("运行本机渲染采样…", "Measuring rendering performance…"));
        try
        {
            await Task.Delay(850);
            await File.WriteAllTextAsync(Path.Combine(Preferences.Home, "benchmark.ready"), AppVersion);
            var frames = new List<double>(2048);
            var clock = Stopwatch.StartNew();
            void Frame(object? sender, object args) => frames.Add(clock.Elapsed.TotalMilliseconds);
            CompositionTarget.Rendering += Frame;
            try
            {
                var sections = Enum.GetValues<Pages.Section>();
                for (int i = 0; i < 30; i++)
                {
                    var board = DesignBoard.Empty;
                    foreach (var tech in Knowledge.All.Take(5 + i % 3)) board = Studio.Add(board, tech.Id);
                    board = Studio.Connect(Studio.Connect(board, "react", "aspnet"), "aspnet", "sqlserver");
                    var baseDesign = _plan.Design ?? Studio.New().Design!;
                    var firstId = baseDesign.AllGroups()[0].Id;
                    var nextDesign = baseDesign.SelectGroup(firstId).WithActive(board);
                    if (nextDesign.AllGroups().Length < 2)
                        nextDesign = nextDesign.AddGroup(Loc.Pick("备选方案", "Alternative"));
                    var secondId = nextDesign.AllGroups()[1].Id;
                    nextDesign = nextDesign.CopyGroupAcross(firstId, secondId).SelectGroup(firstId);
                    _plan = _plan with { Design = nextDesign };
                    _globalCart.Sync(_plan, Glass);
                    // Start one tab after Home so all 30 calls actually change tabs.
                    Go(sections[(i + 1) % sections.Length]);
                    await Task.Delay(320);
                }
            }
            finally { CompositionTarget.Rendering -= Frame; }
            var intervals = frames.Zip(frames.Skip(1), (a, b) => b - a).Order().ToArray();
            double? Percentile(double percentile) => intervals.Length == 0 ? null :
                Math.Round(intervals[(int)Math.Ceiling(intervals.Length * percentile) - 1], 2);
            var result = new
            {
                Version = AppVersion, ClientWidthDip = Root.ActualWidth, ClientHeightDip = Root.ActualHeight,
                Scale = Root.XamlRoot.RasterizationScale,
                Glass = SystemBackdrop != null, Motion = Visuals.Motion && Visuals.System.AnimationsEnabled,
                LocalAcrylic = Dock.Background is AcrylicBrush,
                AnimatedSwitches = _animatedSwitches, CompletedExits = _completedExits,
                SampleMs = clock.ElapsedMilliseconds, SelectionChanges = 30, RenderingCallbacks = frames.Count,
                MedianCallbackIntervalMs = Percentile(.50), P95CallbackIntervalMs = Percentile(.95),
                MaxCallbackIntervalMs = Percentile(1), IntervalsAbove33ms = intervals.Count(ms => ms > 33.34)
            };
            await Task.Run(() => File.WriteAllText(Path.Combine(Preferences.Home, "rendering.json"),
                JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true })));
        }
        finally { _closing = true; Close(); }
    }
}
