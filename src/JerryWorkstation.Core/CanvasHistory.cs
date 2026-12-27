namespace JerryWorkstation.Core;

/// <summary>Undo for canvas coordinates and edges. The cart owns membership and deployment.</summary>
public sealed class CanvasHistory
{
    private const int Limit = 40;
    private readonly List<DesignBoard> _undo = [], _redo = [];
    private Guid _project;
    private string? _group;
    private DesignBoard _current = DesignBoard.Empty;

    public bool CanUndo => _undo.Count != 0;
    public bool CanRedo => _redo.Count != 0;

    public void Clear()
    {
        _undo.Clear();
        _redo.Clear();
    }

    // Called on every external edit, including while the canvas page is cached.
    public void Synchronize(Guid project, string group, DesignBoard board)
    {
        if (project != _project || group != _group || board.Nodes.Length == 0)
        {
            Clear();
            _project = project;
            _group = group;
        }
        else if (!ReferenceEquals(board, _current) && (CanUndo || CanRedo))
        {
            var live = board.Nodes.ToDictionary(n => n.Id);
            bool Retained(DesignEdge edge) => live.ContainsKey(edge.From) && live.ContainsKey(edge.To);
            // External layout/edge replacement (e.g. copy across groups) starts a new history.
            if (_current.Nodes.Any(n => live.TryGetValue(n.Id, out var next) && (n.X != next.X || n.Y != next.Y))
                || !_current.Edges.Where(Retained).SequenceEqual(board.Edges))
                Clear();
            else
            {
                Rebase(_undo);
                Rebase(_redo);
            }

            void Rebase(List<DesignBoard> stack)
            {
                var newer = board;
                for (int i = stack.Count - 1; i >= 0; i--)
                {
                    var saved = stack[i].Nodes.ToDictionary(n => n.Id);
                    var nodes = board.Nodes.Select(n => saved.TryGetValue(n.Id, out var old)
                        ? n with { X = old.X, Y = old.Y } : n).ToArray();
                    var edges = stack[i].Edges.Where(Retained).ToArray();
                    // Removing a node can erase the entire effect of its old edits.
                    if (newer.Nodes.SequenceEqual(nodes) && newer.Edges.SequenceEqual(edges))
                        stack.RemoveAt(i);
                    else
                        newer = stack[i] = new DesignBoard(nodes, edges);
                }
            }
        }
        _current = board;
    }

    public void Record(DesignBoard next)
    {
        if (_current.Nodes.SequenceEqual(next.Nodes) && _current.Edges.SequenceEqual(next.Edges)) return;
        if (_undo.Count == Limit) _undo.RemoveAt(0);
        _undo.Add(_current);
        _redo.Clear();
        _current = next;
    }

    public DesignBoard Undo() => Restore(_undo, _redo);
    public DesignBoard Redo() => Restore(_redo, _undo);

    private DesignBoard Restore(List<DesignBoard> source, List<DesignBoard> target)
    {
        if (source.Count == 0) return _current;
        target.Add(_current);
        _current = source[^1];
        source.RemoveAt(source.Count - 1);
        return _current;
    }
}
