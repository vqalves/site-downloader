using SiteDownloader.Core.Entities;

namespace SiteDownloader.Core.Services;

public interface IUrlRewriter
{
    /// <summary>
    /// Rewrites URLs in HTML content to use relative paths for local resources
    /// </summary>
    string RewriteHtmlUrls(string htmlContent, string baseUrl, string htmlFilePath, Dictionary<string, ResourceInfo> resourceMap);

    /// <summary>
    /// Rewrites URLs in CSS content to use relative paths for local resources
    /// </summary>
    string RewriteCssUrls(string cssContent, string baseUrl, string cssFilePath, Dictionary<string, ResourceInfo> resourceMap);
}
