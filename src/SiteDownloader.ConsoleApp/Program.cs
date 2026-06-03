using System.CommandLine;
using SiteDownloader.Core.Entities;
using SiteDownloader.Core.Services;

// Define command line options
var urlOption = new Option<string[]>(
    name: "--url",
    description: "URL(s) to download. Can be specified multiple times. If not provided, will prompt interactively.")
{
    IsRequired = false,
    AllowMultipleArgumentsPerToken = false
};
urlOption.AddAlias("-u");

var outputOption = new Option<string?>(
    name: "--output",
    description: "Output folder where downloaded content will be saved. If not provided, will prompt interactively.")
{
    IsRequired = false
};
outputOption.AddAlias("-o");

var headerOption = new Option<string[]>(
    name: "--header",
    description: "HTTP header in format 'Key:Value'. Can be specified multiple times. If not provided, will prompt interactively unless --no-headers is used.",
    getDefaultValue: () => Array.Empty<string>())
{
    AllowMultipleArgumentsPerToken = false
};
headerOption.AddAlias("-h");

var noHeadersOption = new Option<bool>(
    name: "--no-headers",
    description: "Skip prompting for headers interactively.",
    getDefaultValue: () => false);

var cookieOption = new Option<string[]>(
    name: "--cookie",
    description: "Cookie in format 'Key:Value'. Can be specified multiple times. If not provided, will prompt interactively unless --no-cookies is used.",
    getDefaultValue: () => Array.Empty<string>())
{
    AllowMultipleArgumentsPerToken = false
};
cookieOption.AddAlias("-c");

var noCookiesOption = new Option<bool>(
    name: "--no-cookies",
    description: "Skip prompting for cookies interactively.",
    getDefaultValue: () => false);

// Create root command
var rootCommand = new RootCommand("Site Downloader - Downloads websites with their resources")
{
    urlOption,
    outputOption,
    headerOption,
    noHeadersOption,
    cookieOption,
    noCookiesOption
};

rootCommand.SetHandler(async (string[]? urls, string? output, string[] headers, bool noHeaders, string[] cookies, bool noCookies) =>
{
    // Interactive prompts for missing values
    var urlList = new List<string>();

    // Get URLs
    if (urls == null || urls.Length == 0)
    {
        Console.WriteLine("Enter URL(s) to download (one per line, empty line to finish):");
        while (true)
        {
            Console.Write("> ");
            var url = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(url))
                break;
            urlList.Add(url);
        }

        if (urlList.Count == 0)
        {
            Console.WriteLine("Error: At least one URL is required.");
            return;
        }
    }
    else
    {
        urlList.AddRange(urls);
    }

    // Get output folder
    if (string.IsNullOrEmpty(output))
    {
        Console.Write("Enter output folder: ");
        output = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(output))
        {
            Console.WriteLine("Error: Output folder is required.");
            return;
        }
    }

    // Parse headers from command line
    var headerDict = new Dictionary<string, string>();
    foreach (var header in headers)
    {
        var parts = header.Split(':', 2);
        if (parts.Length == 2)
        {
            headerDict[parts[0].Trim()] = parts[1].Trim();
        }
        else
        {
            Console.WriteLine($"Warning: Invalid header format '{header}'. Expected 'Key:Value'");
        }
    }

    // Get headers interactively if none provided and not disabled
    if (headers.Length == 0 && !noHeaders)
    {
        Console.WriteLine("Enter HTTP headers (format 'Key:Value', one per line, empty line to finish):");
        while (true)
        {
            Console.Write("> ");
            var header = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(header))
                break;

            var parts = header.Split(':', 2);
            if (parts.Length == 2)
            {
                headerDict[parts[0].Trim()] = parts[1].Trim();
            }
            else
            {
                Console.WriteLine($"Warning: Invalid header format '{header}'. Expected 'Key:Value'");
            }
        }
    }

    // Parse cookies from command line
    var cookieDict = new Dictionary<string, string>();
    foreach (var cookie in cookies)
    {
        var parts = cookie.Split(':', 2);
        if (parts.Length == 2)
        {
            cookieDict[parts[0].Trim()] = parts[1].Trim();
        }
        else
        {
            Console.WriteLine($"Warning: Invalid cookie format '{cookie}'. Expected 'Key:Value'");
        }
    }

    // Get cookies interactively if none provided and not disabled
    if (cookies.Length == 0 && !noCookies)
    {
        Console.WriteLine("Enter cookies (format 'Key:Value', one per line, empty line to finish):");
        while (true)
        {
            Console.Write("> ");
            var cookie = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(cookie))
                break;

            var parts = cookie.Split(':', 2);
            if (parts.Length == 2)
            {
                cookieDict[parts[0].Trim()] = parts[1].Trim();
            }
            else
            {
                Console.WriteLine($"Warning: Invalid cookie format '{cookie}'. Expected 'Key:Value'");
            }
        }
    }

    // Initialize services
    var filePathResolver = new FilePathResolver();
    var urlRewriter = new UrlRewriter(filePathResolver);
    var httpClient = new HttpClient();
    httpClient.Timeout = TimeSpan.FromMinutes(5);
    var resourceDownloader = new ResourceDownloader(filePathResolver, httpClient);
    var siteDownloaderService = new SiteDownloaderService(filePathResolver, urlRewriter, resourceDownloader);

    // Install Playwright browsers if needed
    Console.WriteLine("Checking Playwright browser installation...");
    try
    {
        var exitCode = Microsoft.Playwright.Program.Main(new[] { "install", "chromium" });
        if (exitCode != 0)
        {
            Console.WriteLine("Warning: Playwright browser installation may have issues.");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Warning: Could not verify Playwright installation: {ex.Message}");
    }

    Console.WriteLine($"Starting downloads to folder: {output}");
    Console.WriteLine($"URLs to download: {urlList.Count}");
    Console.WriteLine();

    var results = new List<DownloadResult>();

    // Process each URL
    foreach (var url in urlList)
    {
        var request = new DownloadRequest
        {
            Url = url,
            OutputFolder = output,
            Headers = headerDict,
            Cookies = cookieDict
        };

        var result = await siteDownloaderService.DownloadSiteAsync(request);
        results.Add(result);

        Console.WriteLine();
    }

    // Summary
    Console.WriteLine("=== Download Summary ===");
    Console.WriteLine($"Total URLs: {results.Count}");
    Console.WriteLine($"Successful: {results.Count(r => r.Success)}");
    Console.WriteLine($"Failed: {results.Count(r => !r.Success)}");

    if (results.Any(r => !r.Success))
    {
        Console.WriteLine();
        Console.WriteLine("Failed URLs:");
        foreach (var failed in results.Where(r => !r.Success))
        {
            Console.WriteLine($"  - {failed.Url}: {failed.ErrorMessage}");
        }
    }

}, urlOption, outputOption, headerOption, noHeadersOption, cookieOption, noCookiesOption);

return await rootCommand.InvokeAsync(args);
