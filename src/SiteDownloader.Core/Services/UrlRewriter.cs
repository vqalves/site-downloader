using System.Text.RegularExpressions;
using HtmlAgilityPack;
using SiteDownloader.Core.Entities;

namespace SiteDownloader.Core.Services;

public class UrlRewriter : IUrlRewriter
{
    private readonly IFilePathResolver _filePathResolver;

    public UrlRewriter(IFilePathResolver filePathResolver)
    {
        _filePathResolver = filePathResolver;
    }

    public string RewriteHtmlUrls(string htmlContent, string baseUrl, string htmlFilePath, Dictionary<string, ResourceInfo> resourceMap)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(htmlContent);

        // Rewrite <img src="...">
        RewriteAttributes(doc, "//img", "src", baseUrl, htmlFilePath, resourceMap);

        // Rewrite <link href="..."> (CSS, icons, etc.)
        RewriteAttributes(doc, "//link[@href]", "href", baseUrl, htmlFilePath, resourceMap);

        // Rewrite <script src="...">
        RewriteAttributes(doc, "//script[@src]", "src", baseUrl, htmlFilePath, resourceMap);

        // Rewrite <source src="..."> and <source srcset="...">
        RewriteAttributes(doc, "//source[@src]", "src", baseUrl, htmlFilePath, resourceMap);
        RewriteAttributes(doc, "//source[@srcset]", "srcset", baseUrl, htmlFilePath, resourceMap);

        // Rewrite <video src="..."> and <video poster="...">
        RewriteAttributes(doc, "//video[@src]", "src", baseUrl, htmlFilePath, resourceMap);
        RewriteAttributes(doc, "//video[@poster]", "poster", baseUrl, htmlFilePath, resourceMap);

        // Rewrite <audio src="...">
        RewriteAttributes(doc, "//audio[@src]", "src", baseUrl, htmlFilePath, resourceMap);

        // Rewrite <embed src="...">
        RewriteAttributes(doc, "//embed[@src]", "src", baseUrl, htmlFilePath, resourceMap);

        // Rewrite <object data="...">
        RewriteAttributes(doc, "//object[@data]", "data", baseUrl, htmlFilePath, resourceMap);

        // Rewrite inline styles with url()
        RewriteInlineStyles(doc, baseUrl, htmlFilePath, resourceMap);

        return doc.DocumentNode.OuterHtml;
    }

    public string RewriteCssUrls(string cssContent, string baseUrl, string cssFilePath, Dictionary<string, ResourceInfo> resourceMap)
    {
        // Match url(...) in CSS
        var urlPattern = @"url\s*\(\s*['""]?([^'""\)]+)['""]?\s*\)";

        return Regex.Replace(cssContent, urlPattern, match =>
        {
            var url = match.Groups[1].Value.Trim();

            // Skip data URLs, absolute URLs from other domains
            if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
                url.StartsWith("//") ||
                IsExternalUrl(url, baseUrl))
            {
                return match.Value;
            }

            // Convert to absolute URL
            var absoluteUrl = ConvertToAbsoluteUrl(url, baseUrl);

            // Check if we have this resource in our map
            if (resourceMap.TryGetValue(absoluteUrl, out var resourceInfo))
            {
                // Calculate relative path from CSS file to resource
                var relativePath = _filePathResolver.GetRelativePath(cssFilePath, resourceInfo.AbsoluteFilePath);
                // Normalize path separators for URLs
                relativePath = relativePath.Replace('\\', '/');
                return $"url('{relativePath}')";
            }

            return match.Value;
        });
    }

    private void RewriteAttributes(HtmlDocument doc, string xpath, string attributeName, string baseUrl, string htmlFilePath, Dictionary<string, ResourceInfo> resourceMap)
    {
        var nodes = doc.DocumentNode.SelectNodes(xpath);
        if (nodes == null) return;

        foreach (var node in nodes)
        {
            var attribute = node.GetAttributeValue(attributeName, null);
            if (string.IsNullOrEmpty(attribute)) continue;

            // Handle srcset specially (can have multiple URLs)
            if (attributeName.Equals("srcset", StringComparison.OrdinalIgnoreCase))
            {
                node.SetAttributeValue(attributeName, RewriteSrcSet(attribute, baseUrl, htmlFilePath, resourceMap));
                continue;
            }

            // Skip data URLs, anchors, and external URLs
            if (attribute.StartsWith("data:", StringComparison.OrdinalIgnoreCase) ||
                attribute.StartsWith("#") ||
                attribute.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
                attribute.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
                IsExternalUrl(attribute, baseUrl))
            {
                continue;
            }

            // Convert to absolute URL
            var absoluteUrl = ConvertToAbsoluteUrl(attribute, baseUrl);

            // Check if we have this resource in our map
            if (resourceMap.TryGetValue(absoluteUrl, out var resourceInfo))
            {
                // Calculate relative path from HTML file to resource
                var relativePath = _filePathResolver.GetRelativePath(htmlFilePath, resourceInfo.AbsoluteFilePath);
                // Normalize path separators for URLs
                relativePath = relativePath.Replace('\\', '/');
                node.SetAttributeValue(attributeName, relativePath);
            }
        }
    }

    private void RewriteInlineStyles(HtmlDocument doc, string baseUrl, string htmlFilePath, Dictionary<string, ResourceInfo> resourceMap)
    {
        var nodesWithStyle = doc.DocumentNode.SelectNodes("//*[@style]");
        if (nodesWithStyle == null) return;

        foreach (var node in nodesWithStyle)
        {
            var style = node.GetAttributeValue("style", null);
            if (string.IsNullOrEmpty(style)) continue;

            var rewrittenStyle = RewriteCssUrls(style, baseUrl, htmlFilePath, resourceMap);
            node.SetAttributeValue("style", rewrittenStyle);
        }
    }

    private string RewriteSrcSet(string srcSet, string baseUrl, string htmlFilePath, Dictionary<string, ResourceInfo> resourceMap)
    {
        // srcset format: "url1 1x, url2 2x" or "url1 100w, url2 200w"
        var parts = srcSet.Split(',');
        var rewrittenParts = new List<string>();

        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            var spaceParts = trimmed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (spaceParts.Length == 0) continue;

            var url = spaceParts[0];
            var descriptor = spaceParts.Length > 1 ? spaceParts[1] : "";

            if (!IsExternalUrl(url, baseUrl) && !url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                var absoluteUrl = ConvertToAbsoluteUrl(url, baseUrl);
                if (resourceMap.TryGetValue(absoluteUrl, out var resourceInfo))
                {
                    var relativePath = _filePathResolver.GetRelativePath(htmlFilePath, resourceInfo.AbsoluteFilePath);
                    relativePath = relativePath.Replace('\\', '/');
                    url = relativePath;
                }
            }

            rewrittenParts.Add(string.IsNullOrEmpty(descriptor) ? url : $"{url} {descriptor}");
        }

        return string.Join(", ", rewrittenParts);
    }

    private bool IsExternalUrl(string url, string baseUrl)
    {
        // Check if it's already an absolute HTTP/HTTPS URL
        if (Uri.TryCreate(url, UriKind.Absolute, out var absoluteUri))
        {
            // Only check for external if it's an HTTP/HTTPS URL
            if (absoluteUri.Scheme == Uri.UriSchemeHttp || absoluteUri.Scheme == Uri.UriSchemeHttps)
            {
                var baseUri = new Uri(baseUrl);
                return !string.Equals(absoluteUri.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase);
            }
        }

        // Relative URLs are not external
        return false;
    }

    private string ConvertToAbsoluteUrl(string url, string baseUrl)
    {
        // Check if it's already an absolute HTTP/HTTPS URL
        if (Uri.TryCreate(url, UriKind.Absolute, out var absoluteUriDirect))
        {
            // Only return as-is if it's an HTTP/HTTPS URL
            if (absoluteUriDirect.Scheme == Uri.UriSchemeHttp || absoluteUriDirect.Scheme == Uri.UriSchemeHttps)
            {
                return url;
            }
        }

        // Convert relative URL to absolute
        var baseUri = new Uri(baseUrl);
        var absoluteUri = new Uri(baseUri, url);
        return absoluteUri.ToString();
    }
}
