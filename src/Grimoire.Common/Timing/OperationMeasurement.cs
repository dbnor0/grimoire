using System.Diagnostics;

namespace Grimoire.Common.Timing;

/// <summary>Returned by <see cref="OperationTimer.Measure"/>; records the elapsed time on dispose.</summary>
public readonly struct OperationMeasurement : IDisposable
{
    private readonly OperationTimer _timer;
    private readonly string _name;
    private readonly long _startTimestamp;

    public OperationMeasurement(OperationTimer timer, string name, long startTimestamp)
    {
        _timer = timer;
        _name = name;
        _startTimestamp = startTimestamp;
    }

    public void Dispose() => _timer.Record(_name, Stopwatch.GetElapsedTime(_startTimestamp).TotalMilliseconds);
}
