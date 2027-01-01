using JerryWorkstation.Core;

internal static class PresetTests
{
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidDataException(message);
    }

    public static void Run()
    {
        var empty = Studio.New().Design!;
        foreach (var starter in Enum.GetValues<Starter>())
        {
            var preset = new DesignPreset(empty, starter);
            Check(empty.Active().Nodes.Length == 0 && preset.IsExample && preset.NewLinks > 0, "Preview modified source");
            var copy = preset.Apply(empty);
            Check(copy.AllGroups().Length == 2 && copy.Active().Edges.Length == preset.NewLinks, "Starter missing links");
            Check(new DesignPreset(copy).Apply(copy).AllGroups().Length == 2, "Repeated starter duplicated");
            if (starter == Starter.Desktop)
                Check(copy.Active().Nodes.Select(n => n.Location).Distinct().Count() == 1, "Local database must be local");
        }

        var board = new[] { "sqlserver", "react", "aspnet", "efcore" }.Aggregate(DesignBoard.Empty, Studio.Add);
        board = Studio.Move(board, "react", 501, 319);
        board = Studio.Connect(Studio.Assign(board, "sqlserver", "厂区 A"), "react", "aspnet", "私有协议");
        var design = empty.WithActive(board);
        var preview = new DesignPreset(design);
        Check(!preview.IsExample && preview.NewLinks == 2 && preview.NewLocations == 3 &&
              preview.Board.Nodes.Select(n => n.Id).Order().SequenceEqual(board.Nodes.Select(n => n.Id).Order()) &&
              preview.Board.Edges[0] == board.Edges[0] && preview.Board.Nodes.Single(n => n.Id == "sqlserver").Location == "厂区 A",
              "Manual data or cart selection changed");
        var result = preview.Apply(design);
        Check(ReferenceEquals(result.AllGroups()[0].Board, board) && board.Nodes[1].X == 501 &&
              board.Edges.Length == 1 && board.Nodes[1].Location == Studio.Unassigned, "Source was overwritten");
        var again = result.SelectGroup("g1");
        var repeated = new DesignPreset(again).Apply(again);
        Check(repeated.AllGroups().Length == 2, "Identical group duplicated");
        bool stale = false;
        try { preview.Apply(result); } catch (InvalidOperationException) { stale = true; }
        Check(stale, "Stale preview accepted");
        var ambiguous = design.WithActive(Studio.Add(board, "fastapi"));
        Check(new DesignPreset(ambiguous).NewLinks == 0, "Guessed between multiple APIs");
        var full = empty;
        for (int i = 1; i < WorkspaceDesign.MaxGroups; i++) full = full.AddGroup(i.ToString());
        var atLimit = new DesignPreset(full);
        bool refused = false;
        try { atLimit.Apply(full); } catch (InvalidOperationException) { refused = true; }
        Check(!atLimit.CanApply && refused, "Group cap exceeded");
        Console.WriteLine("PASS  Starters, links, custom labels, ambiguity, duplicates, stale preview and group cap");

        var plan = Studio.New("设备 42") with { Design = result, Notes = "原始说明" };
        try
        {
            Loc.SetLanguage(Loc.EnglishUS);
            var text = MarkdownExporter.Render(plan, "test@example.org");
            Check(text.Contains("## Requirements") && text.Contains("### Deployment topology")
                && text.Contains("## Contact the author") && text.Contains("Pending") && text.Contains("Unassigned")
                && text.Contains("私有协议") && text.Contains("厂区 A") && text.Contains("原始说明")
                && text.Contains(Knowledge.Get("react").Url) && !text.Contains("工作台核对项")
                && plan.Design == result && Studio.Unassigned == "待分配", "English report or stored data failed");
            Loc.SetLanguage("invalid");
            Check(MarkdownExporter.Render(plan).Contains("## 项目需求"), "Missing Chinese fallback");
        }
        finally { Loc.SetLanguage(Loc.Chinese); }
        Console.WriteLine("PASS  English Markdown, original project text, links and Chinese fallback");
    }
}
