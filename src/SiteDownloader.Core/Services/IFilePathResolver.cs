namespace SiteDownloader.Core.Services;

public interface IFilePathResolver
{
    /// <summary>
    /// Converts a URL to a local file path
    /// </summary>
    string GetLocalPathForUrl(string url, string baseUrl);

    /// <summary>
    /// Gets the HTML file path for a given URL
    /// </summary>
    string GetHtmlFilePath(string url, string outputFolder);

    /// <summary>
    /// Gets the resource file path for a given URL
    /// </summary>
    string GetResourceFilePath(string resourceUrl, string baseUrl, string outputFolder);

    /// <summary>
    /// Calculates relative path from one file to another
    /// </summary>
    string GetRelativePath(string fromPath, string toPath);
}
