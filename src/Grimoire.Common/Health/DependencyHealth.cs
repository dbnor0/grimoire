namespace Grimoire.Common.Health;

/// <summary>Health of one dependency (MariaDB, Elasticsearch, file storage).</summary>
public class DependencyHealth
{
    public string Status { get; set; } = null!;
    public double DurationMs { get; set; }
    public string? Description { get; set; }
    public string? Error { get; set; }
}
