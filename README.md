# Simple Tools

Small, fast utilities for everyday tasks, all in one web app. It's built with ASP.NET Core Blazor (.NET 8).

The first tools work with PDFs:

- **Merge PDFs**: combine several PDF files into a single document, in the order you choose.
- **Split PDF**: save every page of a PDF as its own file, downloaded together as a ZIP archive.

Files are processed in memory on the server and are never written to disk.

## Features

- Left sidebar to switch between tools; it collapses into a menu button on small screens
- Drag-and-drop upload, or click to browse
- Add files across several selections and reorder them before merging
- Clear status messages, with the reason when a file is skipped or fails
- Dark theme

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Optional: Visual Studio 2022 (17.8 or later) with the *ASP.NET and web development* workload

## Getting started

### Visual Studio

1. Open `SimpleTools.sln`.
2. Choose the `https` or `http` launch profile and press **F5**.

### Command line

```bash
dotnet run --project SimplePDFTools/SimpleTools.csproj --launch-profile https
```

Then open <https://localhost:7018> (or <http://localhost:5143> with the `http` profile).

## Using the tools

| Tool | Page | What you get |
|---|---|---|
| Merge PDFs | `/merge-pdf` | `merged.pdf`, with the files in the order shown in the list |
| Split PDF | `/split-pdf` | `<file name>-pages.zip`, containing `page-1.pdf`, `page-2.pdf`, … |

Limits: up to 50 MB per file and 50 files per selection. Only `.pdf` files are accepted.

## HTTP API

The PDF functions are also available as endpoints. Both expect a `multipart/form-data` request.

| Method | Endpoint | Form field | Response |
|---|---|---|---|
| `POST` | `/api/pdf/merge` | `files` (one or more PDFs) | `merged.pdf` |
| `POST` | `/api/pdf/split` | `file` (one PDF) | `split-pages.zip` |

Example:

```bash
curl -k -F "files=@a.pdf" -F "files=@b.pdf" https://localhost:7018/api/pdf/merge -o merged.pdf
curl -k -F "file=@document.pdf" https://localhost:7018/api/pdf/split -o pages.zip
```

> The endpoints are meant for local use and have no authentication. Add protection before you make the app public.

## Project structure

```
SimpleTools.sln
SimplePDFTools/                  Project folder (contains SimpleTools.csproj)
├── Program.cs                   App setup and the /api/pdf endpoints
├── Components/
│   ├── App.razor                HTML shell (stylesheets, scripts)
│   ├── Layout/                  MainLayout (sidebar + content) and NavMenu
│   ├── Pages/                   Home, MergePdf, SplitPdf (+ template demo pages)
│   └── Shared/                  PdfFilePicker and StatusAlert, used by the tools
├── Models/PdfFile.cs            A picked PDF held in memory
├── Services/PdfService.cs       Merge and split logic (PdfSharpCore)
└── wwwroot/                     app.css (theme), pdf-download.js, Bootstrap
```

### Adding a new tool

1. Create a page in `Components/Pages/` with its own `@page "/your-tool"` route.
2. Add a `NavLink` for it to `Components/Layout/NavMenu.razor`, under an existing or new section.
3. Optionally add a card for it on `Components/Pages/Home.razor`.

## Built with

- [ASP.NET Core Blazor](https://learn.microsoft.com/aspnet/core/blazor/) (interactive server rendering)
- [PdfSharpCore](https://github.com/ststeiger/PdfSharpCore) (MIT) for PDF processing
- [Bootstrap 5](https://getbootstrap.com/) and [Bootstrap Icons](https://icons.getbootstrap.com/) (MIT)

## License

Released under the [MIT License](LICENSE.txt).
