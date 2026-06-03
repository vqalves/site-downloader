using SiteDownloader.Core.Entities;

namespace SiteDownloader.Core.Services;

public class ResourceDownloader : IResourceDownloader
{
    private readonly IFilePathResolver _filePathResolver;
    private readonly HttpClient _httpClient;

    public ResourceDownloader(IFilePathResolver filePathResolver, HttpClient httpClient)
    {
        _filePathResolver = filePathResolver;
        _httpClient = httpClient;
    }

    public async Task<ResourceInfo?> DownloadResourceAsync(
        string resourceUrl,
        string baseUrl,
        string outputFolder,
        IReadOnlyDictionary<string, string> headers,
        IReadOnlyDictionary<string, string> cookies,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Create request
            using var request = new HttpRequestMessage(HttpMethod.Get, resourceUrl);

            // Add headers
            foreach (var header in headers)
            {
                request.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            // Add cookies as Cookie header
            if (cookies.Any())
            {
                var cookieHeader = string.Join("; ", cookies.Select(kvp => $"{kvp.Key}={kvp.Value}"));
                request.Headers.TryAddWithoutValidation("Cookie", cookieHeader);
            }

            // Download resource
            using var response = await _httpClient.SendAsync(request, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"Failed to download resource {resourceUrl}: {response.StatusCode}");
                return null;
            }

            // Get content
            var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);

            // Determine local path
            var localPath = _filePathResolver.GetResourceFilePath(resourceUrl, baseUrl, outputFolder);

            // Ensure directory exists
            var directory = Path.GetDirectoryName(localPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Save to disk
            await File.WriteAllBytesAsync(localPath, content, cancellationToken);

            return new ResourceInfo
            {
                Url = resourceUrl,
                LocalPath = Path.GetRelativePath(outputFolder, localPath),
                AbsoluteFilePath = localPath
            };
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error downloading resource {resourceUrl}: {ex.Message}");
            return null;
        }
    }
}
