# Simple Tools

Small, fast utilities for everyday tasks, all in one web app. It's built with Blazor WebAssembly (.NET 8).

**Live:** <https://imanesso.github.io/SimpleTools/>

Tools:

- **Merge PDFs**: combine several PDF files into a single document, in the order you choose.
- **Split PDF**: save every page of a PDF as its own file, or split it into page ranges you choose (e.g. `1-3, 4-8, 9-12`), downloaded together as a ZIP archive.
- **Edit pages**: keep only the pages you choose, or remove them, and download the new PDF.
- **Images to PDF**: turn JPG and PNG images into one PDF, one image per page, as large as the image or fitted on A4.
- **Minigolf**: keep score for a round of minigolf, with any number of holes, a stroke limit and a live ranking.
- **Padel**: run an Americano or King of the Court for 4 to 12 players on one court, or keep score of a normal 1 vs 1 or 2 vs 2 match.

The whole app runs in your browser. **Nothing is uploaded**: PDFs are processed on your own device, and games are saved only in your browser.

## Features

- Left sidebar to switch between tools; it collapses into a menu button on small screens
- PDFs: drag-and-drop or click to browse, add files across several selections and reorder them before merging
- Minigolf: hole-by-hole score entry with big + / − buttons for phones, a full scorecard, and a ranking where equal totals share a place
- Padel: fair match planning with changing partners (Americano), a 15-30-40 scoreboard with a queue and undo (King of the Court), or a normal match with sets, tiebreaks and undo
- Games survive a page reload
- Clear status messages, with the reason when something is skipped or fails
- Dark theme
- No server needed: hosted as static files on GitHub Pages

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or newer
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
| Split PDF | `/split-pdf` | `<file name>-pages.zip`, containing `page-1.pdf`, `page-2.pdf`, …; by ranges `<file name>-1-3.pdf`, … (a single range downloads the PDF directly) |
| Edit pages | `/edit-pdf` | `<file name>-edited.pdf`, with the kept pages in their original order |
| Images to PDF | `/images-to-pdf` | `images.pdf` (or `<image name>.pdf` for a single image), one page per image in the order shown. JPG photos go in unchanged and are turned upright; PNGs are stored as high-quality JPEG on white; "Smaller file" scales large images down to 2000 pixels |
| Minigolf | `/minigolf` | A scorecard with totals and a ranking, saved in the browser |
| Padel | `/padel` | Match planning or a live scoreboard, with a ranking, saved in the browser |

PDF limits: up to 50 MB per file and 50 files per selection. Only `.pdf` files are accepted (Images to PDF takes `.jpg`, `.jpeg` and `.png`). Very large files depend on the memory of the device you use.

Minigolf rules: up to 12 players and 1–36 holes (18 by default). The stroke limit per hole is 7 by default and can be set from 3 to 12; a hole can't be scored higher than the limit. Fewest strokes wins. **New game** clears the scores but keeps the players and settings.

Padel rules:

- **Americano** (4–12 players): every match shares out a fixed number of points (24 by default), and each player gets their team's points. Whoever has played least is always next; after that, the app prefers new partners, then new opponents and enough rest. The ranking uses the average per match.
- **King of the Court** (5–12 players): one game or best of three games, counted 15-30-40 with or without AD, or in simple points. Winners stay as kings, losers go to the back of the queue. Every match won is worth 1 point, for kings and challengers. An even number of players keeps fixed pairs; with an odd number the partners change. Optionally, all teams are mixed after the kings stayed 1 to 5 times in a row: everyone gets a new partner, whoever waited longest plays next, and the kings go to the back of the queue.
- **Normal match** (1 vs 1 or 2 vs 2): one set or best of three sets, games counted 15-30-40 with or without AD (golden point at 40-40), and a tiebreak to 7 at 6-6. With best of three, the third set can be a super tiebreak to 10. The first 2 or 4 players in the list play; in 2 vs 2, players 1 and 2 play against 3 and 4.
- Players can join late or pause at any time, as long as four are left to play.

The first visit downloads the .NET runtime (about 3 MB compressed). The PDF libraries (another 0.8 MB) are only downloaded when a PDF tool is opened. After that the browser caches everything.

## Deployment (GitHub Pages)

Every push to `main` builds and publishes the site with the workflow in [`.github/workflows/deploy-pages.yml`](.github/workflows/deploy-pages.yml). You can also start it by hand from the **Actions** tab.

The workflow:

1. publishes the app in Release mode,
2. sets `<base href>` in `index.html` to the repository path (`/SimpleTools/`),
3. copies `index.html` to `404.html`, so links such as `/SimpleTools/merge-pdf` work when opened directly,
4. adds `.nojekyll`, so GitHub Pages keeps the `_framework` folder,
5. deploys the result to GitHub Pages.

**One-time setup:** in the repository on GitHub, open **Settings → Pages** and set **Source** to **GitHub Actions**.

## Project structure

```
SimpleTools.sln
.github/workflows/deploy-pages.yml   Build and publish to GitHub Pages
SimplePDFTools/                      Project folder (contains SimpleTools.csproj)
├── Program.cs                       App startup (Blazor WebAssembly)
├── Components/
│   ├── App.razor                    Router and "page not found" view
│   ├── Layout/                      MainLayout (sidebar + content) and NavMenu
│   ├── Pages/                       Home, MergePdf, SplitPdf, EditPdf, ImagesToPdf, Minigolf, Padel
│   └── Shared/                      Parts used by the pages: PDF file picker and loader, page selector, player list, padel views, status message
├── Models/
│   ├── PdfFile.cs                   A picked PDF or image held in memory
│   ├── ImagesToPdfOptions.cs        Images to PDF: page size, orientation and image placement
│   ├── JpegImage.cs                 Reads a JPEG's size and rotation tag, so photos go into the PDF unchanged
│   ├── PageRanges.cs                Page lists like "1-3, 5": parsing and formatting
│   ├── MinigolfGame.cs              Minigolf: scores, stroke limit, totals and ranking
│   ├── PlayerRoster.cs              Adding, renaming and ordering players, for all games
│   ├── PadelSession.cs              Padel: players, settings and the running game
│   ├── PadelAmericano.cs            Americano: match planning and ranking
│   ├── PadelKing.cs                 King of the Court: queue, undo and ranking
│   ├── PadelMatch.cs                Normal match: teams, sets, tiebreaks and undo
│   └── PadelScore.cs                Counting rallies: 15-30-40, AD, games; the rules for King and normal matches
├── Services/
│   ├── PdfService.cs                Merge, split, keep pages and images to PDF (PdfSharpCore)
│   └── GameStorage.cs               Saves the games in the browser (localStorage)
└── wwwroot/                         index.html, app.css (theme), pdf-download.js, Bootstrap
```

### Adding a new tool

1. Create a page in `Components/Pages/` with its own `@page "/your-tool"` route.
2. Add a `NavLink` for it to `Components/Layout/NavMenu.razor`, under an existing or new section.
3. Optionally add a card for it on `Components/Pages/Home.razor`.

Use relative links (`href="your-tool"`, not `href="/your-tool"`), so they keep working under `/SimpleTools/` on GitHub Pages.

If the tool works with PDFs, wrap its content in `<PdfLibraryLoader>` (see `MergePdf.razor`). It downloads the PDF libraries when the page is opened; without it, PDF code fails because the libraries aren't loaded.

## Built with

- [Blazor WebAssembly](https://learn.microsoft.com/aspnet/core/blazor/) (.NET 8)
- [PdfSharpCore](https://github.com/ststeiger/PdfSharpCore) (MIT) for PDF processing
- [Bootstrap 5](https://getbootstrap.com/) and [Bootstrap Icons](https://icons.getbootstrap.com/) (MIT)

## License

Released under the [MIT License](LICENSE.txt).
