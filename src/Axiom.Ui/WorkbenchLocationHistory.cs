namespace Axiom.Ui;

public sealed class WorkbenchLocationHistory<TLocation> where TLocation : class
{
    private readonly IList<TLocation> _back;
    private readonly IList<TLocation> _forward;

    public WorkbenchLocationHistory() : this(new List<TLocation>(), new List<TLocation>()) { }

    public WorkbenchLocationHistory(IList<TLocation> back, IList<TLocation> forward)
    {
        ArgumentNullException.ThrowIfNull(back);
        ArgumentNullException.ThrowIfNull(forward);
        if (ReferenceEquals(back, forward)) throw new ArgumentException("History directions require separate collections.", nameof(forward));
        _back    = back;
        _forward = forward;
    }

    public bool CanNavigate(bool forward) => (forward ? _forward : _back).Count > 0;

    public void RecordDeparture(TLocation? previous)
    {
        if (previous is not null) _back.Add(previous);
        _forward.Clear();
    }

    public bool TryTakeNext(bool forward, out TLocation? location)
    {
        var locations = forward ? _forward : _back;
        if (locations.Count == 0)
        {
            location = null;
            return false;
        }
        location = locations[^1];
        locations.RemoveAt(locations.Count - 1);
        return true;
    }

    public void RecordReturn(bool forward, TLocation? previous)
    {
        if (previous is not null) (forward ? _back : _forward).Add(previous);
    }

    public void Clear()
    {
        _back.Clear();
        _forward.Clear();
    }
}
