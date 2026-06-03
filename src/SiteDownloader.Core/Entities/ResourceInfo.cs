namespace SiteDownloader.Core.Entities;

public class ResourceInfo
{
    public required string Url { get; init; }
    public required string LocalPath { get; init; }
    public required string AbsoluteFilePath { get; init; }
}
