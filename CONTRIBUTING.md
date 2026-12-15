# Contributing to BunBot

Thank you for helping improve **BunBot**! Whether you're fixing a bug, polishing XAML, adding tests, or improving performance, this guide keeps the codebase clean and consistent.

---

## Development Setup

1. **OS:** Windows 10 or Windows 11 (x64)
2. **SDK:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
3. **IDE:** Visual Studio 2022+ (with `.NET desktop development`) or VS Code / CLI

```powershell
git clone https://github.com/OussamaSpring/BunBot.git
cd BunBot
dotnet restore BunBot.sln
dotnet build BunBot.sln
dotnet test BunBot.sln
```

---

## Project Rules (Important)

1. **Respect One-Way Dependencies:**
   ```text
   BunBot.App  ──▶  BunBot.ViewModels  ──▶  BunBot.Services  ──▶  BunBot.Data  ──▶  BunBot.Models
   ```
   A lower layer must never reference a higher layer.
2. **Keep ViewModels UI-Free:** `BunBot.ViewModels` must not reference `Application.Current` or WPF control/window types (except injected `Dispatcher` and `ICommand`).
3. **Stay Model-Agnostic:** Never hardcode per-model branches (e.g., `if (model.Id == ...)`), prompt templates, or tokenizers. Rely on GGUF metadata and `LLamaSharp`.
4. **Use Design Tokens in XAML:** Never hardcode hex colors, font sizes, spacing, or corner radii in Views—reference keys from `BunBot.App/Styles/Tokens/`. Always use `DynamicResource` for theme brushes so Light/Dark switching stays live.
5. **Preserve Privacy:** Do not add telemetry, analytics, or unrequested network calls.

---

## Pull Request Workflow

1. Fork the repository and create a branch from `main` (e.g., `fix/chat-scroll` or `feat/voice-input`).
2. Follow [Conventional Commits](https://www.conventionalcommits.org/): `feat:`, `fix:`, `style:`, `perf:`, `docs:`, `test:`, `chore:`.
3. Keep changes focused and minimal.
4. Run `dotnet build BunBot.sln` (0 warnings/0 errors) and `dotnet test BunBot.sln` (all tests passing) before submitting.
5. Fill out the PR template clearly, including screenshots for any UI change.
