# Umbraco Forms Email2Pdf

[![NuGet](https://img.shields.io/nuget/v/Umbraco.Community.Forms.Email2Pdf.svg)](https://www.nuget.org/packages/Umbraco.Community.Forms.Email2Pdf)
[![Build](https://github.com/AaronSadlerUK/Umbraco.Community.Forms.Email2Pdf/actions/workflows/build.yml/badge.svg)](https://github.com/AaronSadlerUK/Umbraco.Community.Forms.Email2Pdf/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

An Umbraco Forms workflow that sends the built-in **"Send email with template (Razor)"** email with a **PDF copy of the email attached**.

PDFs are rendered with Chromium via [CefSharp](https://github.com/cefsharp/CefSharp), so they look exactly like the email does in a browser. It's free and open source, so there's no PDF library licence to buy.

## Features

- **The built-in workflow, plus a PDF.** It extends Umbraco Forms' own Razor email workflow, so you get the same settings, the same templates and the same behaviour.
- **Chromium rendering.** Modern CSS, web fonts and images all render as they would in a browser.
- **Never loses a submission.** If the PDF can't be rendered, the email is still sent without it, and the error is logged.
- **Tidy subjects and file names.** HTML is stripped from the subject (for example when a rich text placeholder is used), and the PDF is named after the subject.
- **Forgiving sender address.** `name@example.com;` and other multi-address values are reduced to the first address.
- **Configurable.** Paper size, margins, CSS media type, concurrency and timeout can all be set in `appsettings.json`.

## Requirements

| | |
|---|---|
| Umbraco CMS / Forms | 17.x |
| .NET | 10, **Windows** (`net10.0-windows`). Chromium Embedded Framework is Windows-only. |
| Hosting | Windows, 64-bit: IIS, or Azure App Service with a 64-bit worker process |

## Installation

```bash
dotnet add package Umbraco.Community.Forms.Email2Pdf
```

Your web project must target Windows and set a runtime identifier, so the Chromium files are copied to the output:

```xml
<PropertyGroup>
  <TargetFramework>net10.0-windows</TargetFramework>
  <RuntimeIdentifier>win-x64</RuntimeIdentifier>
  <SelfContained>false</SelfContained>
</PropertyGroup>
```

Exclude CefSharp from Umbraco's assembly scanning in `appsettings.json`. Otherwise Umbraco tries to load the Chromium sub-process assembly at startup:

```json
{
  "Umbraco": {
    "CMS": {
      "TypeFinder": {
        "AdditionalAssemblyExclusionEntries": [ "CefSharp" ]
      }
    }
  }
}
```

## Usage

1. Open a form in the backoffice and go to **Workflows**.
2. Add **"Send email with template (Razor) and PDF"**.
3. Configure it exactly as you would the built-in Razor email workflow.

Each email that the workflow sends gets a PDF of the email body attached, named after the subject.

## Configuration

All settings are optional. These are the defaults:

```json
{
  "Email2Pdf": {
    "PaperWidth": 8.27,
    "PaperHeight": 11.69,
    "MarginTop": 0.98,
    "MarginBottom": 0.98,
    "MarginLeft": 1.02,
    "MarginRight": 1.02,
    "CssMediaType": "screen",
    "PrintBackground": true,
    "MaxConcurrentRenders": 2,
    "RenderTimeoutSeconds": 60,
    "DefaultFileName": "form"
  }
}
```

- **Paper and margins:** in inches. The defaults give A4, with page content just under 600 CSS pixels wide, so email templates' mobile styles (`max-width: 600px`) apply.
- **`CssMediaType`:** `screen` makes the PDF look like the email. Use `print` to apply your template's print styles instead.
- **`WorkflowId`:** only for migrating. If you're replacing your own "email with PDF" workflow type, set this to that type's ID and your existing form workflows will use this package without being edited.

### Using a different renderer

PDFs are produced by `IHtmlToPdfRenderer`. Register your own implementation before the package's composer runs to use another engine.

## How it works

The workflow subclasses Umbraco Forms' `SendRazorEmail` and passes it a wrapped `IWorkflowEmailService`. When the built-in workflow has rendered the email and is about to send it, the wrapper:

1. renders the email HTML to a PDF in an off-screen Chromium browser;
2. attaches the PDF;
3. hands the email to Umbraco Forms' own email service.

Chromium starts the first time a PDF is needed, on a dedicated thread, and shuts down with the application.

## Licence

[MIT](LICENSE). CefSharp is BSD licensed, and Chromium is BSD-style licensed.
