namespace Grimoire.Common.Outbox;

public enum OutboxStatus
{
    Pending,
    Processed,

    /// <summary>Gave up after too many failed attempts; needs a manual retry.</summary>
    Parked,
}
