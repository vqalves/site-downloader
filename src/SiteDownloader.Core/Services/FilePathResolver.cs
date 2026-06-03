using System.Text.RegularExpressions;

namespace SiteDownloader.Core.Services;

public class FilePathResolver : IFilePathResolver
{
    public string GetLocalPathForUrl(string url, string baseUrl)
    {
        var uri = new Uri(url);
        var baseUri = new Uri(baseUrl);

        // Get the path component
        var path = uri.AbsolutePath.TrimStart('/');

        // Remove leading slash if present
        if (string.IsNullOrEmpty(path))
        {
            path = "index";
        }

        return path;
    }

    public string GetHtmlFilePath(string url, string outputFolder)
    {
        var uri = new Uri(url);
        var path = uri.AbsolutePath.TrimStart('/');

        // Handle root path
        if (string.IsNullOrEmpty(path))
        {
            path = "index";
        }

        // Handle query string - concatenate to filename
        var fileName = Path.GetFileName(path);
        if (string.IsNullOrEmpty(fileName))
        {
            fileName = "index";
        }

        var directory = Path.GetDirectoryName(path) ?? "";

        // Process query string
        if (!string.IsNullOrEmpty(uri.Query))
        {
            var queryPart = uri.Query.TrimStart('?');
            // Replace special characters with underscores
            queryPart = Regex.Replace(queryPart, @"[^\w\-]", "_");
            fileName = $"{Path.GetFileNameWithoutExtension(fileName)}_{queryPart}";
        }

        // Add .html extension if not present
        if (!fileName.EndsWith(".html", StringComparison.OrdinalIgnoreCase) &&
            !fileName.EndsWith(".htm", StringComparison.OrdinalIgnoreCase))
        {
            fileName += ".html";
        }

        var fullPath = Path.Combine(outputFolder, directory, fileName);
        return Path.GetFullPath(fullPath);
    }

    public string GetResourceFilePath(string resourceUrl, string baseUrl, string outputFolder)
    {
        var uri = new Uri(resourceUrl);
        var path = uri.AbsolutePath.TrimStart('/');

        if (string.IsNullOrEmpty(path))
        {
            path = "resource";
        }

        var fullPath = Path.Combine(outputFolder, path);
        return Path.GetFullPath(fullPath);
    }

    public string GetRelativePath(string fromPath, string toPath)
    {
        var fromUri = new Uri(fromPath);
        var toUri = new Uri(toPath);

        if (fromUri.Scheme != toUri.Scheme)
        {
            return toPath;
        }

        var relativeUri = fromUri.MakeRelativeUri(toUri);
        var relativePath = Uri.UnescapeDataString(relativeUri.ToString());

        // Convert forward slashes to the appropriate separator
        relativePath = relativePath.Replace('/', Path.DirectorySeparatorChar);

        return relativePath;
    }
}
