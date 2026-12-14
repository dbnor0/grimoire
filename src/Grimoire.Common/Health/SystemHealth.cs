namespace Grimoire.Common.Health;

/// <summary>Overall health: Healthy, Degraded or Unhealthy, with one entry per dependency.</summary>
public class SystemHealth
{
    public string Status { get; set; } = null!;
    public double TotalMs { get; set; }
    public Dictionary<string, DependencyHealth> Checks { get; set; } = [];
}
