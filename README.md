# Site Downloader

A .NET Core 8.0 application that downloads websites with all their resources (images, CSS, JavaScript, fonts, videos, audio, etc.) using a headless browser to handle JavaScript-rendered content.

## Features

- Downloads HTML pages with JavaScript-rendered content using Playwright
- Downloads all same-domain resources (images, CSS, JS, fonts, videos, audio, PDFs, etc.)
- Rewrites URLs in HTML and CSS files to use relative paths for offline viewing
- Respects page structure when saving files
- Handles query strings in URLs
- Supports custom HTTP headers
- Processes multiple URLs in a single run
- Interactive mode when parameters are not provided
- Continues downloading other URLs if one fails

## Installation

1. Clone the repository
2. Run `dotnet restore` to install dependencies
3. Run `dotnet build` to build the solution
4. Playwright will automatically install Chromium on first run

## Usage

### Command-Line Mode

```bash
dotnet run --project src/SiteDownloader.ConsoleApp -- --url <url> --output <folder> [--header <key>:<value>] [--no-headers]
```

### Parameters

- `--url` or `-u`: URL(s) to download. Can be specified multiple times for multiple URLs
- `--output` or `-o`: Output folder where downloaded content will be saved
- `--header` or `-h`: HTTP header in format 'Key:Value'. Can be specified multiple times
- `--no-headers`: Skip prompting for headers interactively

### Interactive Mode

If you don't provide any parameters, the application will prompt you interactively:

```bash
dotnet run --project src/SiteDownloader.ConsoleApp
```

You'll be asked to enter:
1. URL(s) to download (one per line, empty line to finish)
2. Output folder
3. HTTP headers (optional, one per line, empty line to finish) - unless `--no-headers` is used

### Examples

#### Download a single page with headers
```bash
dotnet run --project src/SiteDownloader.ConsoleApp -- \
  --url https://example.com/page \
  --output ./downloads \
  --header "Authorization:Bearer token123" \
  --header "User-Agent:CustomBot/1.0"
```

#### Download multiple pages
```bash
dotnet run --project src/SiteDownloader.ConsoleApp -- \
  --url https://example.com/page1 \
  --url https://example.com/page2 \
  --output ./downloads
```

#### Interactive mode without headers prompt
```bash
dotnet run --project src/SiteDownloader.ConsoleApp -- --no-headers
```

## How It Works

1. Opens the URL in a headless Chromium browser using Playwright
2. Waits up to 10 seconds for the page to load and network to be idle
3. Extracts HTML content after JavaScript execution
4. Identifies all same-domain resources (images, CSS, JS, fonts, videos, etc.)
5. Downloads each resource once (deduplication)
6. Processes CSS files to download referenced resources (fonts, images)
7. Rewrites URLs in HTML and CSS to use relative paths
8. Saves files respecting the original URL structure

## File Naming Convention

- HTML files: Saved based on URL path
  - `domain.com/` → `{output}/index.html`
  - `domain.com/users` → `{output}/users.html`
  - `domain.com/export?format=pdf` → `{output}/export_format_pdf.html`
- Resources: Saved preserving their URL path
  - `domain.com/css/styles.css` → `{output}/css/styles.css`
  - `domain.com/images/logo.png` → `{output}/images/logo.png`

## Project Structure

### SiteDownloader.ConsoleApp
Entry point of the system with command-line argument parsing and interactive prompts.

### SiteDownloader.Core
Core logic containing:

#### Entities
- `DownloadRequest`: Immutable request data with URL, output folder, and headers
- `DownloadResult`: Result of a download operation
- `ResourceInfo`: Information about downloaded resources

#### Services
- `FilePathResolver`: Converts URLs to local file paths
- `UrlRewriter`: Rewrites URLs in HTML and CSS to use relative paths
- `ResourceDownloader`: Downloads resources via HTTP
- `SiteDownloaderService`: Main orchestrator using Playwright

## Requirements

- .NET Core 8.0
- Internet connection for downloading sites
- Disk space for downloaded content

## Error Handling

- Failed resource downloads are logged but don't stop the process
- Failed page downloads are reported in the summary
- Invalid headers are logged as warnings
- Authentication is handled via custom headers (user must provide auth tokens)

## Limitations

- Only downloads resources from the same domain
- External CDN resources are not downloaded (URLs remain as-is)
- Does not follow links recursively (only downloads specified URLs)
- 10-second timeout for page loading
