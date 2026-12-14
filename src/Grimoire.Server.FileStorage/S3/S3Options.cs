namespace Grimoire.Server.FileStorage.S3;

/// <summary>The <c>FileStorage</c> configuration section.</summary>
public class S3Options
{
    public const string SectionName = "FileStorage";

    public string ServiceUrl { get; set; } = "http://localhost:8333";
    public string AccessKey { get; set; } = null!;
    public string SecretKey { get; set; } = null!;
    public string Bucket { get; set; } = "grimoire";
}
