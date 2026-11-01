namespace Axiom.Ui;

public sealed class WorkbenchTabHistory<TTab> where TTab : class
{
    private readonly List<TTab> _recent = [];
    private TTab[]? _cycle;
    private int _cycleIndex;

    public bool IsCycling => _cycle is not null;

    public void Remember(TTab active, IReadOnlyList<TTab> open)
    {
        _recent.RemoveAll(tab => !Contains(open, tab) || ReferenceEquals(tab, active));
        if (Contains(open, active)) _recent.Insert(0, active);
    }

    public TTab? Step(TTab active, IReadOnlyList<TTab> open, int direction)
    {
        if (direction is not (-1 or 1)) throw new ArgumentOutOfRangeException(nameof(direction));
        if (open.Count < 2) return null;
        if (_cycle is null)
        {
            Remember(active, open);
            _cycle = _recent.Concat(open).Distinct<TTab>(ReferenceEqualityComparer.Instance).ToArray();
            _cycleIndex = 0;
        }
        for (var attempt = 0; attempt < _cycle.Length; attempt++)
        {
            _cycleIndex = (_cycleIndex + direction + _cycle.Length) % _cycle.Length;
            var target = _cycle[_cycleIndex];
            if (Contains(open, target)) return target;
        }
        return null;
    }

    public void End(TTab? active, IReadOnlyList<TTab> open)
    {
        Cancel();
        if (active is not null) Remember(active, open);
    }

    public void Cancel()
    {
        _cycle = null;
    }

    public void Clear()
    {
        Cancel();
        _recent.Clear();
    }

    private static bool Contains(IReadOnlyList<TTab> open, TTab tab)
    {
        return open.Any(candidate => ReferenceEquals(candidate, tab));
    }
}
