using System.Text.RegularExpressions;
using Microsoft.Playwright;
using SiteDownloader.Core.Entities;

namespace SiteDownloader.Core.Services;

public class SiteDownloaderService : ISiteDownloaderService
{
    private readonly IFilePathResolver _filePathResolver;
    private readonly IUrlRewriter _urlRewriter;
    private readonly IResourceDownloader _resourceDownloader;

    public SiteDownloaderService(
        IFilePathResolver filePathResolver,
        IUrlRewriter urlRewriter,
        IResourceDownloader resourceDownloader)
    {
        _filePathResolver = filePathResolver;
        _urlRewriter = urlRewriter;
        _resourceDownloader = resourceDownloader;
    }

    public async Task<DownloadResult> DownloadSiteAsync(DownloadRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            Console.WriteLine($"Starting download of {request.Url}...");

            // Ensure output folder exists
            Directory.CreateDirectory(request.OutputFolder);

            // Initialize Playwright
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = true
            });

            var context = await browser.NewContextAsync();

            // Add custom headers
            if (request.Headers.Any())
            {
                await context.SetExtraHTTPHeadersAsync(request.Headers.ToDictionary(kvp => kvp.Key, kvp => kvp.Value));
            }

            // Add cookies
            if (request.Cookies.Any())
            {
                var baseUri = new Uri(request.Url);
                var cookieList = request.Cookies.Select(kvp => new Cookie
                {
                    Name = kvp.Key,
                    Value = kvp.Value,
                    Domain = baseUri.Host,
                    Path = "/"
                }).ToList();

                await context.AddCookiesAsync(cookieList);
            }

            var page = await context.NewPageAsync();

            // Navigate to the URL
            await page.GotoAsync(request.Url, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.NetworkIdle,
                Timeout = 10000
            });

            // Get the HTML content
            var htmlContent = await page.ContentAsync();

            // Get all resource URLs from the page
            var resourceUrls = await ExtractResourceUrlsAsync(page, request.Url);

            Console.WriteLine($"Found {resourceUrls.Count} resources to download");

            // Download resources
            var resourceMap = new Dictionary<string, ResourceInfo>();
            var downloadedResources = new List<string>();

            foreach (var resourceUrl in resourceUrls)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                // Check if already downloaded
                if (resourceMap.ContainsKey(resourceUrl))
                    continue;

                var resourceInfo = await _resourceDownloader.DownloadResourceAsync(
                    resourceUrl,
                    request.Url,
                    request.OutputFolder,
                    request.Headers,
                    request.Cookies,
                    cancellationToken);

                if (resourceInfo != null)
                {
                    resourceMap[resourceUrl] = resourceInfo;
                    downloadedResources.Add(resourceInfo.LocalPath);
                    Console.WriteLine($"Downloaded: {resourceInfo.LocalPath}");

                    // If it's a CSS file, process it for url() references
                    if (IsCssFile(resourceUrl))
                    {
                        await ProcessCssFileAsync(resourceInfo, request, resourceMap, downloadedResources, cancellationToken);
                    }
                }
            }

            // Determine HTML file path
            var htmlFilePath = _filePathResolver.GetHtmlFilePath(request.Url, request.OutputFolder);

            // Rewrite HTML URLs to use relative paths
            var rewrittenHtml = _urlRewriter.RewriteHtmlUrls(htmlContent, request.Url, htmlFilePath, resourceMap);

            // Save HTML
            var htmlDirectory = Path.GetDirectoryName(htmlFilePath);
            if (!string.IsNullOrEmpty(htmlDirectory))
            {
                Directory.CreateDirectory(htmlDirectory);
            }

            await File.WriteAllTextAsync(htmlFilePath, rewrittenHtml, cancellationToken);

            Console.WriteLine($"Saved HTML to: {htmlFilePath}");
            Console.WriteLine($"Download completed successfully for {request.Url}");

            return new DownloadResult
            {
                Url = request.Url,
                Success = true,
                SavedHtmlPath = htmlFilePath,
                DownloadedResources = downloadedResources
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error downloading {request.Url}: {ex.Message}");
            return new DownloadResult
            {
                Url = request.Url,
                Success = false,
                ErrorMessage = ex.Message
            };
        }
    }

    private async Task<List<string>> ExtractResourceUrlsAsync(IPage page, string baseUrl)
    {
        var urls = new HashSet<string>();
        var baseUri = new Uri(baseUrl);

        // Extract URLs from various elements
        var selectors = new Dictionary<string, string>
        {
            { "img", "src" },
            { "link[rel='stylesheet']", "href" },
            { "link[rel='icon']", "href" },
            { "link[rel='shortcut icon']", "href" },
            { "link[rel='apple-touch-icon']", "href" },
            { "script", "src" },
            { "source", "src" },
            { "audio", "src" },
            { "embed", "src" },
            { "object", "data" }
        };

        foreach (var (selector, attribute) in selectors)
        {
            var elements = await page.QuerySelectorAllAsync(selector);
            foreach (var element in elements)
            {
                var url = await element.GetAttributeAsync(attribute);
                if (!string.IsNullOrEmpty(url))
                {
                    var absoluteUrl = ConvertToAbsoluteUrl(url, baseUrl);
                    if (absoluteUrl != null && IsSameDomain(absoluteUrl, baseUri))
                    {
                        urls.Add(absoluteUrl);
                    }
                }
            }
        }

        // Handle video elements separately (both src and poster attributes)
        var videoElements = await page.QuerySelectorAllAsync("video");
        foreach (var element in videoElements)
        {
            // Check for src attribute
            var srcUrl = await element.GetAttributeAsync("src");
            if (!string.IsNullOrEmpty(srcUrl))
            {
                var absoluteUrl = ConvertToAbsoluteUrl(srcUrl, baseUrl);
                if (absoluteUrl != null && IsSameDomain(absoluteUrl, baseUri))
                {
                    urls.Add(absoluteUrl);
                }
            }

            // Check for poster attribute
            var posterUrl = await element.GetAttributeAsync("poster");
            if (!string.IsNullOrEmpty(posterUrl))
            {
                var absoluteUrl = ConvertToAbsoluteUrl(posterUrl, baseUrl);
                if (absoluteUrl != null && IsSameDomain(absoluteUrl, baseUri))
                {
                    urls.Add(absoluteUrl);
                }
            }
        }

        // Extract srcset URLs
        var srcsetElements = await page.QuerySelectorAllAsync("[srcset]");
        foreach (var element in srcsetElements)
        {
            var srcset = await element.GetAttributeAsync("srcset");
            if (!string.IsNullOrEmpty(srcset))
            {
                var srcsetUrls = ParseSrcSet(srcset, baseUrl, baseUri);
                foreach (var url in srcsetUrls)
                {
                    urls.Add(url);
                }
            }
        }

        // Extract URLs from inline styles
        var elementsWithStyle = await page.QuerySelectorAllAsync("[style]");
        foreach (var element in elementsWithStyle)
        {
            var style = await element.GetAttributeAsync("style");
            if (!string.IsNullOrEmpty(style))
            {
                var styleUrls = ExtractUrlsFromCss(style, baseUrl, baseUri);
                foreach (var url in styleUrls)
                {
                    urls.Add(url);
                }
            }
        }

        return urls.ToList();
    }

    private async Task ProcessCssFileAsync(
        ResourceInfo cssResource,
        DownloadRequest request,
        Dictionary<string, ResourceInfo> resourceMap,
        List<string> downloadedResources,
        CancellationToken cancellationToken)
    {
        try
        {
            // Read CSS content
            var cssContent = await File.ReadAllTextAsync(cssResource.AbsoluteFilePath, cancellationToken);

            // Extract URLs from CSS
            var cssUrls = ExtractUrlsFromCss(cssContent, request.Url, new Uri(request.Url));

            // Download resources referenced in CSS
            foreach (var url in cssUrls)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                if (resourceMap.ContainsKey(url))
                    continue;

                var resourceInfo = await _resourceDownloader.DownloadResourceAsync(
                    url,
                    request.Url,
                    request.OutputFolder,
                    request.Headers,
                    request.Cookies,
                    cancellationToken);

                if (resourceInfo != null)
                {
                    resourceMap[url] = resourceInfo;
                    downloadedResources.Add(resourceInfo.LocalPath);
                    Console.WriteLine($"Downloaded (from CSS): {resourceInfo.LocalPath}");
                }
            }

            // Rewrite CSS URLs
            var rewrittenCss = _urlRewriter.RewriteCssUrls(cssContent, request.Url, cssResource.AbsoluteFilePath, resourceMap);

            // Save rewritten CSS
            await File.WriteAllTextAsync(cssResource.AbsoluteFilePath, rewrittenCss, cancellationToken);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error processing CSS file {cssResource.LocalPath}: {ex.Message}");
        }
    }

    private List<string> ExtractUrlsFromCss(string cssContent, string baseUrl, Uri baseUri)
    {
        var urls = new List<string>();
        var urlPattern = @"url\s*\(\s*['""]?([^'""\)]+)['""]?\s*\)";

        var matches = Regex.Matches(cssContent, urlPattern);
        foreach (Match match in matches)
        {
            var url = match.Groups[1].Value.Trim();

            if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                continue;

            var absoluteUrl = ConvertToAbsoluteUrl(url, baseUrl);
            if (absoluteUrl != null && IsSameDomain(absoluteUrl, baseUri))
            {
                urls.Add(absoluteUrl);
            }
        }

        return urls;
    }

    private List<string> ParseSrcSet(string srcset, string baseUrl, Uri baseUri)
    {
        var urls = new List<string>();
        var parts = srcset.Split(',');

        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            var spaceParts = trimmed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (spaceParts.Length == 0) continue;

            var url = spaceParts[0];
            var absoluteUrl = ConvertToAbsoluteUrl(url, baseUrl);
            if (absoluteUrl != null && IsSameDomain(absoluteUrl, baseUri))
            {
                urls.Add(absoluteUrl);
            }
        }

        return urls;
    }

    private string? ConvertToAbsoluteUrl(string url, string baseUrl)
    {
        try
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
        catch (Exception ex)
        {
            Console.WriteLine($"Error converting URL '{url}' with base '{baseUrl}': {ex.Message}");
            return null;
        }
    }

    private bool IsSameDomain(string url, Uri baseUri)
    {
        try
        {
            var uri = new Uri(url);
            return string.Equals(uri.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private bool IsCssFile(string url)
    {
        try
        {
            var uri = new Uri(url);
            var path = uri.AbsolutePath.ToLowerInvariant();
            return path.EndsWith(".css");
        }
        catch
        {
            return false;
        }
    }
}
