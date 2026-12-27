using JerryWorkstation.Core;

internal static class CanvasHistoryTests
{
    internal static void Run()
    {
        var h = new CanvasHistory();
        var project = Guid.NewGuid();
        void Sync(DesignBoard board) => h.Synchronize(project, "g1", board);
        static void Expect(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }
        static void Same(DesignBoard actual, DesignBoard expected, string reason) =>
            Expect(actual.Nodes.SequenceEqual(expected.Nodes) && actual.Edges.SequenceEqual(expected.Edges), reason);

        var original = Studio.Add(Studio.Add(DesignBoard.Empty, "react"), "aspnet");
        var moved = Studio.Move(original, "react", 102, 130);
        Sync(original);
        h.Record(moved);
        var added = Studio.Assign(Studio.Add(moved, "docker"), "aspnet", "生产主机");
        Sync(added);
        var beforeMove = Studio.Move(added, "react", original.Nodes[0].X, original.Nodes[0].Y);
        Same(h.Undo(), beforeMove, "Undo reverted membership or deployment.");
        var reconfigured = Studio.Assign(beforeMove, "docker", "主机 B");
        Sync(reconfigured);
        h.Record(reconfigured.Snapshot());
        var redone = Studio.Assign(added, "docker", "主机 B");
        Same(h.Redo(), redone, "Redo reverted deployment.");

        var linked = Studio.Connect(redone, "react", "aspnet", "HTTPS");
        h.Record(linked);
        h.Record(Studio.LabelEdge(linked, "react", "aspnet", "内部"));
        Same(h.Undo(), linked, "Label undo failed.");
        var removed = Studio.Remove(linked, "aspnet");
        Sync(removed);
        Expect(!h.CanRedo, "Removed node retained a stale label in redo.");
        var readded = Studio.Add(removed, "aspnet");
        Sync(readded);
        var expected = Studio.Move(readded, "react", original.Nodes[0].X, original.Nodes[0].Y);
        Same(h.Undo(), expected, "Removed node returned with stale edges or location.");
        Expect(!h.CanUndo, "Pruned link left a no-op undo step.");
        h.Record(Studio.Arrange(expected));
        Expect(!h.CanRedo, "New edit did not invalidate redo.");
        Sync(DesignBoard.Empty);
        Expect(!h.CanUndo && !h.CanRedo, "Empty board retained history.");

        Sync(original);
        h.Record(moved);
        Sync(Studio.Move(moved, "aspnet", 920, 25));
        Expect(!h.CanUndo, "External layout replacement retained old edits.");
        Sync(original);
        h.Record(moved);
        h.Synchronize(project, "g2", moved);
        Expect(!h.CanUndo, "Shared history across groups.");
        h.Record(original);
        h.Undo();
        h.Synchronize(Guid.NewGuid(), "g2", moved);
        Expect(!h.CanRedo, "Shared history across projects.");
        Sync(original);
        h.Record(moved);
        h.Clear();
        Sync(moved.Snapshot());
        Expect(!h.CanUndo && !h.CanRedo, "Reloading the same project kept history.");
        for (int i = 0; i < 50; i++) h.Record(Studio.Move(moved, "react", i, 35));
        int steps = 0;
        while (h.CanUndo) { h.Undo(); steps++; }
        Expect(steps == 40, "Unexpected undo capacity.");
        Console.WriteLine("PASS  Canvas undo/redo preserves cart, deployment, removals, labels and project/group boundaries");
    }
}
