# Site Downloader

A .NET Core 8.0 application that downloads websites with all their resources (images, CSS, JavaScript, fonts, videos, audio, etc.) using a headless browser to handle JavaScript-rendered content.

This project was vibe coded using Claude. There might be errors. For internal user only.

## Features

- Downloads HTML pages with JavaScript-rendered content using Playwright
- Downloads all same-domain resources (images, CSS, JS, fonts, videos, audio, PDFs, etc.)
- Advanced image handling with srcset attributes
- Recursive CSS processing to download referenced resources (fonts, images, etc.)
- Extracts resources from inline styles with `url()` references
- Rewrites URLs in HTML and CSS files to use relative paths for offline viewing
- Respects page structure when saving files
- Handles query strings in URLs
- Supports custom HTTP headers and cookies
- Processes multiple URLs in a single run
- Interactive mode when parameters are not provided
- Continues downloading other URLs if one fails
- 5-minute timeout for large resource downloads

## Installation

1. Clone the repository
2. Run `dotnet restore` to install dependencies
3. Run `dotnet build` to build the solution
4. Playwright will automatically install Chromium on first run

## Usage

### Command-Line Mode

```bash
dotnet run --project src/SiteDownloader.ConsoleApp -- --url <url> --output <folder> [--header <key>:<value>] [--cookie <key>:<value>] [--no-headers] [--no-cookies]
```

### Parameters

- `--url` or `-u`: URL(s) to download. Can be specified multiple times for multiple URLs
- `--output` or `-o`: Output folder where downloaded content will be saved
- `--header` or `-h`: HTTP header in format 'Key:Value'. Can be specified multiple times
- `--cookie` or `-c`: Cookie in format 'Key:Value'. Can be specified multiple times
- `--no-headers`: Skip prompting for headers interactively
- `--no-cookies`: Skip prompting for cookies interactively

### Interactive Mode

If you don't provide any parameters, the application will prompt you interactively:

```bash
dotnet run --project src/SiteDownloader.ConsoleApp
```

You'll be asked to enter:
1. URL(s) to download (one per line, empty line to finish)
2. Output folder
3. HTTP headers (optional, one per line, empty line to finish) - unless `--no-headers` is used
4. Cookies (optional, one per line, empty line to finish) - unless `--no-cookies` is used

### Examples

#### Download a single page with headers and cookies
```bash
dotnet run --project src/SiteDownloader.ConsoleApp -- \
  --url https://example.com/page \
  --output ./downloads \
  --header "Authorization:Bearer token123" \
  --header "User-Agent:CustomBot/1.0" \
  --cookie "sessionId:abc123" \
  --cookie "theme:dark"
```

#### Download multiple pages
```bash
dotnet run --project src/SiteDownloader.ConsoleApp -- \
  --url https://example.com/page1 \
  --url https://example.com/page2 \
  --output ./downloads
```

#### Interactive mode without headers and cookies prompts
```bash
dotnet run --project src/SiteDownloader.ConsoleApp -- --no-headers --no-cookies
```

## How It Works

1. Opens the URL in a headless Chromium browser using Playwright with custom headers and cookies
2. Waits up to 10 seconds for the page to load and network to be idle
3. Extracts HTML content after JavaScript execution
4. Identifies all same-domain resources from multiple sources:
   - Images from `<img>` tags (including `srcset` attributes)
   - Stylesheets from `<link>` tags
   - Icons and favicons
   - JavaScript files from `<script>` tags
   - Media from `<video>`, `<audio>`, and `<source>` tags
   - Embedded content from `<embed>` and `<object>` tags
   - Resources referenced in inline `style` attributes
5. Downloads each resource once with 5-minute timeout (deduplication)
6. Recursively processes CSS files to download referenced resources (fonts, images via `url()`)
7. Rewrites URLs in HTML and CSS to use relative paths for offline viewing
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
- `DownloadRequest`: Immutable request data with URL, output folder, headers, and cookies
- `DownloadResult`: Result of a download operation with success status and error details
- `ResourceInfo`: Information about downloaded resources with URL and file path mappings

#### Services
- `FilePathResolver`: Converts URLs to local file paths, handles query strings
- `UrlRewriter`: Rewrites URLs in HTML and CSS to use relative paths, handles srcset and inline styles
- `ResourceDownloader`: Downloads resources via HTTP with custom headers and cookies
- `SiteDownloaderService`: Main orchestrator using Playwright for JavaScript rendering

## Requirements

- .NET Core 8.0
- Internet connection for downloading sites
- Disk space for downloaded content

## Error Handling

- Failed resource downloads are logged but don't stop the process
- Failed page downloads are reported in the summary with detailed error messages
- Invalid headers and cookies are logged as warnings
- Stack traces included for debugging
- Authentication is handled via custom headers and cookies (user must provide auth tokens/session data)
- Each URL processed independently - failures don't affect other URLs in batch

## Limitations

- Only downloads resources from the same domain
- External CDN resources are not downloaded (URLs remain as-is)
- Does not follow links recursively (only downloads specified URLs)
- 10-second timeout for page loading
