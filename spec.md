# About project
This project is used to download a site based on its URL.

## How it works
Open site URL, load the asynchronous information and when everything is ready, extract the HTML content and binary files (including images, CSS, js and everything else).
The extracted content must be saved in a folder specified by the user.
The files saved inside the folder must respect the structure of the page. For example, if the page is downloading a "/css/styles.css", the file must be placed in "{user_folder}/css/styles.css".
The HTML content must also be saved following the path. FOr example, if the URL is "domain.com/users", the page must be saved in "{user_folder}/users.html"
If the URL contains any query, concatenate the query into the file name, for example URL "domain.com/export?format=pdf", write the file as "export_format_pdf.html"

## Project structure
Developed using .NET Core 8.0

### SiteDownload.ConsoleApp
Entrypoint of the system.
Parameters:
- "--url {url}
- "--output {folder_name}"
- "--header {key}:{value}

Can have multiple URLs and Headers, in which case the user will put the same parameter multiple times.
Header is used to send header values to the HTTP requests. Every URL will send all headers in the parameter
Consume "Core" project to extract and save

### SiteDownload.Core
Contains the logic of the system.
Contains the following folders:
- Service for reusable functions that return deterministic values
- Entities for read-only data structures with multiple parameters