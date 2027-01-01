<div align="center">
  <img src="BunBot.App/Assets/Images/Full_Logo.png" alt="BunBot Logo" width="240" />
  <p><strong>Offline, Online—BunBot's Always On.</strong></p>

  <p>
    A fast, privacy-first <strong>Windows 10 / 11</strong> desktop AI chat application powered locally by
    <strong>llama.cpp</strong> (via <strong>LLamaSharp</strong>). Run any GGUF model completely offline.
  </p>

  <p>
    <a href="https://github.com/OussamaSpring/BunBot/releases/latest">
      <img src="https://img.shields.io/github/v/release/OussamaSpring/BunBot?include_prereleases&style=flat-square&color=7C3AED" alt="Latest Release" />
    </a>
    <img src="https://img.shields.io/badge/.NET-8.0-512BD4?style=flat-square" alt=".NET 8" />
    <img src="https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D4?style=flat-square" alt="Windows 10 and 11" />
    <a href="LICENSE.txt">
      <img src="https://img.shields.io/badge/License-GPLv3-blue?style=flat-square" alt="GPLv3 License" />
    </a>
  </p>

  <p>
    <a href="https://oussamaspring.github.io/BunBot/"><strong>Website &amp; Showcase</strong></a> ·
    <a href="https://github.com/OussamaSpring/BunBot/releases/latest"><strong>Download for Windows</strong></a> ·
    <a href="CONTRIBUTING.md"><strong>Contributing</strong></a> ·
    <a href="https://github.com/OussamaSpring/BunBot/issues"><strong>Report a Bug</strong></a>
  </p>
</div>

---

## Features

- **100% Local & Private:** Zero telemetry, zero cloud APIs, and zero accounts. All chats and downloaded models live locally in `%APPDATA%\BunBot\`.
- **Model-Agnostic GGUF Runtime:** Run any GGUF model via `LLamaSharp` (`llama.cpp`) with automatic GGUF chat-template detection and configurable context size, temperature, threads, and GPU layers.
- **34-Model Built-in Catalog:** Browse and download 34+ famous open-weight models (from `SmolLM2 135M` and `Phi-4` up to `Qwen 2.5 72B` and `Llama 3.3 70B`) with HTTP Range resume, Pause/Resume controls, live speed/ETA, and a custom download folder.
- **Rich Markdown & LaTeX Math:** Native pure-WPF `Markdig` renderer with incremental block streaming, hierarchical headings, nested & task lists, rounded aligned tables, syntax-highlighted code block cards (`AvalonEdit`, Light/Dark theme-aware + one-click copy), blockquotes, and inline/display LaTeX math (`WpfMath`).
- **Document Attachments:** Attach `.pdf`, `.docx`, `.txt`, `.md`, code, or data files as conversation context with fast early-stop extraction.
- **Temporary Chats & Instant Search:** Toggle incognito chats (kept strictly in memory) or search titles and message content in real time.
- **Material Design 3 UI & Auto-Updates:** Responsive Large/Small layouts, Light/Dark/System themes, system-tray background downloads, and automatic delta updates via **Velopack**.

---

## What's New in v1.3.1

- **Model Finder Shortcut in Download Models:** Added a quick compass button next to the search field and a dismissible tip banner linking straight to the online RAM & CPU Model Finder (`model-finder.html`).
- **Model Selector & Downloads Polish:** Kept the **Add model** button visible in the TopBar model dropdown even when models are installed (fixed `216px` width), and pinned active/paused downloads to the top of the Download Models list until finished.
- **Navigation Fix:** Clicking **Add model** or the top-corner download progress pill now opens **Settings → Models → Download models** directly instead of the General tab.
- **Material Design 3 Scrollbars:** Added slim, rounded, theme-aware scrollbars across chats, lists, dropdowns, tables, and code blocks.
- **Landing Page Updates:** Replaced the hero mockup with a real app screenshot, added a dedicated RAM & CPU Model Finder page, and added cache-busting asset versioning.

---

## What's New in v1.3.0

- **Native Pure-WPF Markdown Renderer (`Markdig`):** Replaced `MdXaml` / `FlowDocument` with a custom `Markdig` AST-to-WPF renderer featuring clear heading hierarchy (`H1`–`H6`), nested & task lists, rounded aligned tables (with zebra striping and inline math inside cells), inline code pills, blockquotes, and clean horizontal rules.
- **Syntax-Highlighted Code Blocks (`AvalonEdit`):** Code cards now render with Light/Dark theme-aware syntax highlighting and update in-place during streaming.
- **Reliable LaTeX & Incremental Streaming:** Properly preserves backtick code containing `$` or `\(...\)`, renders inline math inside bold/headings/lists/tables, and updates only changed/trailing blocks while streaming.

---

## What's New in v1.2.1

- **Resilient Download Location Picker:** Changing the default models folder no longer freezes when the previously saved path is missing or on a disconnected external drive.
- **Better Startup Window Placement:** BunBot now opens centered inside your screen's work area at a balanced default size (`1280×800`, scaled down automatically on smaller/high-DPI displays).
- **UI Polish:** Fixed-width update action button in Settings → General.

---

## Architecture

BunBot follows strict one-way MVVM layering across five projects:

```text
BunBot.App  ──▶  BunBot.ViewModels  ──▶  BunBot.Services  ──▶  BunBot.Data  ──▶  BunBot.Models
```

| Project | Target | Responsibility |
|---|---|---|
| `BunBot.Models` | `net8.0` | Plain data models (`Chat`, `Message`, `ModelMetadata`, `UserSettings`) |
| `BunBot.Data` | `net8.0` | SQLite (`Microsoft.Data.Sqlite`), schema initialization, Dapper repositories |
| `BunBot.Services` | `net8.0` | `LlamaCppRuntime`, `ModelRegistry`, `ModelDownloader`, `ChatService`, document extractors, update & export/import interfaces |
| `BunBot.ViewModels` | `net8.0-windows` | MVVM ViewModels & commands (`CommunityToolkit.Mvvm`) with zero UI dependencies |
| `BunBot.App` | `net8.0-windows` | WPF Views, Material 3 design tokens, DI container, `ThemeService`, `TrayService`, `VelopackUpdateService` |
| `BunBot.Tests` | `net8.0` | xUnit repository & service unit tests |

---

## Build from Source

### Prerequisites
- **Windows 10 or 11 (x64)**
- **[.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)** (8.0.x or newer)
- *(Optional)* Visual Studio 2022 with the **.NET desktop development** workload

### Run Locally
```powershell
git clone https://github.com/OussamaSpring/BunBot.git
cd BunBot
dotnet test BunBot.sln
dotnet run --project BunBot.App\BunBot.App.csproj
```

### Package a Self-Contained Release (Velopack)
```powershell
.\installer\pack-velopack.ps1 -Version 1.3.1
```
Outputs the self-contained Windows x64 installer and update packages to `installer\Output\`.

---

## Contributing

Contributions are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) and our [Code of Conduct](CODE_OF_CONDUCT.md) before opening an issue or pull request.

---

## License & Author

Created by **Oussama Azzouz**.  
Licensed under the [GNU General Public License v3.0](LICENSE.txt).
