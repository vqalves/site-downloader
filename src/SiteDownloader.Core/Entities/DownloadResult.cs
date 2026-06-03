namespace SiteDownloader.Core.Entities;

public class DownloadResult
{
    public required string Url { get; init; }
    public required bool Success { get; init; }
    public string? ErrorMessage { get; init; }
    public string? SavedHtmlPath { get; init; }
    public IReadOnlyList<string> DownloadedResources { get; init; } = Array.Empty<string>();
}
