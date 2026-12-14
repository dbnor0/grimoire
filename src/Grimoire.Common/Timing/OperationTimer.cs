using System.Diagnostics;

namespace Grimoire.Common.Timing;

/// <summary>
/// Per-request accumulator of named durations (db, es, es-took, ...). Registered as scoped.
/// Usage: <c>using (timer.Measure("db")) { ... }</c>. Durations with the same name add up.
/// </summary>
public class OperationTimer
{
    private readonly Lock _lock = new();
    private readonly List<KeyValuePair<string, double>> _totals = [];

    public OperationMeasurement Measure(string name) => new(this, name, Stopwatch.GetTimestamp());

    /// <summary>Adds a duration measured elsewhere, e.g. the <c>took</c> value ES reports.</summary>
    public void Record(string name, double milliseconds)
    {
        lock (_lock)
        {
            int index = _totals.FindIndex(kv => kv.Key == name);
            if (index < 0)
                _totals.Add(new(name, milliseconds));
            else
                _totals[index] = new(name, _totals[index].Value + milliseconds);
        }
    }

    /// <summary>Totals in first-recorded order.</summary>
    public IReadOnlyList<KeyValuePair<string, double>> Snapshot()
    {
        lock (_lock)
            return _totals.ToArray();
    }
}
