## Summary

Describe the changes in this pull request and link any related issue (e.g., `Fixes #12`).

## Type of Change

- [ ] Bug fix
- [ ] New feature
- [ ] UI / UX polish
- [ ] Performance improvement
- [ ] Documentation

## Checklist

- [ ] One-way project layering respected (`App -> ViewModels -> Services -> Data -> Models`)
- [ ] No hardcoded colors, font sizes, or spacing in XAML (uses design tokens & `DynamicResource`)
- [ ] No model-specific inference code (`LLamaSharp` / GGUF stays model-agnostic)
- [ ] `dotnet build BunBot.sln` succeeds with 0 warnings / 0 errors
- [ ] `dotnet test BunBot.sln` passes all tests
- [ ] Screenshots attached (for UI changes)
