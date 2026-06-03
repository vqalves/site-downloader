namespace SiteDownloader.Core.Entities;

public class DownloadRequest
{
    public required string Url { get; init; }
    public required string OutputFolder { get; init; }
    public required IReadOnlyDictionary<string, string> Headers { get; init; }
    public required IReadOnlyDictionary<string, string> Cookies { get; init; }
}
