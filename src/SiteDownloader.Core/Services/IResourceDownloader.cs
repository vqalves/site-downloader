using SiteDownloader.Core.Entities;

namespace SiteDownloader.Core.Services;

public interface IResourceDownloader
{
    /// <summary>
    /// Downloads a resource from a URL and saves it to disk
    /// </summary>
    Task<ResourceInfo?> DownloadResourceAsync(string resourceUrl, string baseUrl, string outputFolder, IReadOnlyDictionary<string, string> headers, IReadOnlyDictionary<string, string> cookies, CancellationToken cancellationToken = default);
}
