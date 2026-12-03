# Umbraco Forms Email2Pdf

[![NuGet](https://img.shields.io/nuget/v/Umbraco.Community.Forms.Email2Pdf.svg)](https://www.nuget.org/packages/Umbraco.Community.Forms.Email2Pdf)
[![Build](https://github.com/AaronSadlerUK/Umbraco.Community.Forms.Email2Pdf/actions/workflows/build.yml/badge.svg)](https://github.com/AaronSadlerUK/Umbraco.Community.Forms.Email2Pdf/actions/workflows/build.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

An Umbraco Forms workflow that sends the built-in **"Send email with template (Razor)"** email with a **PDF copy of the email attached**.

PDFs are rendered by headless Chrome (via [PuppeteerSharp](https://github.com/hardkoded/puppeteer-sharp)) on **Windows, Linux and macOS**, so they look exactly like the email does in a browser. It's free and open source, so there's no PDF library licence to buy.

## Features

- **The built-in workflow, plus a PDF.** It extends Umbraco Forms' own Razor email workflow, so you get the same settings, the same templates and the same behaviour.
- **Chrome rendering, on any OS.** Modern CSS, web fonts and images all render as they would in a browser.
- **Zero setup.** Chrome headless shell is downloaded automatically in the background when the site starts, or point it at a Chrome you've installed.
- **Never loses a submission.** If the PDF can't be rendered, the email is still sent without it, and the error is logged.
- **Tidy subjects and file names.** HTML is stripped from the subject (for example when a rich text placeholder is used), and the PDF is named after the subject.
- **Forgiving sender address.** `name@example.com;` and other multi-address values are reduced to the first address.
- **Configurable.** Paper size, margins, CSS media type, concurrency, timeout and Chrome itself can all be set in `appsettings.json`.

## Requirements

| | |
|---|---|
| Umbraco CMS / Forms | 13 (Forms 13.4 or later) or 17 |
| .NET | 8 (Umbraco 13) or 10 (Umbraco 17) |
| OS | Windows, Linux or macOS, x64 or arm64 |

The site needs to be able to start a Chrome process. On first start it downloads Chrome headless shell (about 100 MB) to a folder in the system temp folder, unless you set `ChromeExecutablePath`.

### Linux and Docker

Chrome needs some system libraries, and fonts. On Debian/Ubuntu-based images (including the official .NET images):

```dockerfile
RUN apt-get update && apt-get install -y --no-install-recommends     libnss3 libatk1.0-0 libatk-bridge2.0-0 libcups2 libdrm2 libxkbcommon0 libxcomposite1     libxdamage1 libxfixes3 libxrandr2 libgbm1 libasound2t64 libpango-1.0-0 libcairo2     fonts-liberation  && rm -rf /var/lib/apt/lists/*
```

### Fonts

The package ships no fonts: Chrome uses the fonts installed on the server.

- **Windows** already has the fonts most email templates use (Arial, Helvetica substitutes, Times New Roman and so on).
- **Linux**: `fonts-liberation` (SIL Open Font License) is metric-compatible with Arial, Times New Roman and Courier New, so the layout matches Windows and only the letter shapes differ slightly.
- **Identical output everywhere:** use an open-licensed web font (for example from Google Fonts) in your email template with `@font-face`.

Microsoft's fonts (Arial and others) are not open source. They can be installed on a Linux server you run with `ttf-mscorefonts-installer`, under Microsoft's licence, but don't include them in images or packages you distribute.

## Installation

```bash
dotnet add package Umbraco.Community.Forms.Email2Pdf
```

That's it: no other code or configuration is needed.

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
    "DefaultFileName": "form",
    "ChromeExecutablePath": null,
    "ChromeDownloadPath": null,
    "ChromeArgs": [],
    "StartChromeOnStartup": true
  }
}
```

- **Paper and margins:** in inches. The defaults give A4, with page content just under 600 CSS pixels wide, so email templates' mobile styles (`max-width: 600px`) apply.
- **`CssMediaType`:** `screen` makes the PDF look like the email. Use `print` to apply your template's print styles instead.
- **`ChromeExecutablePath`:** use an installed Chrome or Chromium (for example `/usr/bin/chromium` in Docker) instead of downloading one.
- **`ChromeDownloadPath`:** where the downloaded Chrome is kept. Defaults to `email2pdf-chrome` in the system temp folder.
- **`ChromeArgs`:** extra Chrome switches for restricted hosts, for example `[ "--single-process", "--no-zygote" ]`.
- **`StartChromeOnStartup`:** download and start Chrome in the background when the site starts, so the first submission doesn't wait.
- **`WorkflowId`:** only for migrating. If you're replacing your own "email with PDF" workflow type, set this to that type's ID and your existing form workflows will use this package without being edited.

### Using a different renderer

PDFs are produced by `IHtmlToPdfRenderer`. To use another engine, register your own implementation in a composer marked `[ComposeBefore(typeof(Email2PdfComposer))]`.

## How it works

The workflow subclasses Umbraco Forms' `SendRazorEmail` and passes it a wrapped `IWorkflowEmailService`. When the built-in workflow has rendered the email and is about to send it, the wrapper:

1. renders the email HTML to a PDF in headless Chrome;
2. attaches the PDF;
3. hands the email to Umbraco Forms' own email service.

One Chrome process is shared by every PDF. It's restarted automatically if it stops, and closed with the application.

## Licence

[MIT](LICENSE). PuppeteerSharp is MIT licensed, and Chrome headless shell is BSD-style licensed.
