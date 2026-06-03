using SiteDownloader.Core.Entities;

namespace SiteDownloader.Core.Services;

public interface ISiteDownloaderService
{
    /// <summary>
    /// Downloads a site and all its resources
    /// </summary>
    Task<DownloadResult> DownloadSiteAsync(DownloadRequest request, CancellationToken cancellationToken = default);
}
