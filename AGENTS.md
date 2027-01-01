# Vela.Avalonia Engineering Guidelines

Repository-wide engineering rules for contributors and coding agents. Keep this document concise enough to read before every task.

## Required References

- Before modifying Avalonia controls, `ControlTheme`s, motion/spring logic, glass/Skia surfaces, virtualization, IME/validation, or headless tests, read [`docs/UI_ARCHITECTURE.md`](docs/UI_ARCHITECTURE.md).
- For build, token regeneration, browser publishing, and release steps, see [`CONTRIBUTING.md`](CONTRIBUTING.md).

## Source of Truth and Change Discipline

- Inspect the current implementation, theme templates, and test call sites before changing code. Never assume behavior from memory or outdated docs.
- Keep changes focused on the agreed scope. Do not refactor unrelated controls or reformat untouched files solely for stylistic polish.
- Discuss new NuGet dependencies before introducing them. Manage all package versions centrally in [`Directory.Packages.props`](Directory.Packages.props) (with shared `AvaloniaVersion` defined in [`Directory.Build.props`](Directory.Build.props)).
- Preserve source and binary compatibility across all six published NuGet packages (`Vela.Avalonia`, `Vela.Avalonia.Data`, `Vela.Avalonia.Glass`, `Vela.Avalonia.Desktop`, `Vela.Avalonia.Charts`, `Vela.Avalonia.Mobile`). Adding an optional parameter changes the CLR signature—keep existing overloads intact. All six libraries enforce public API tracking via `Microsoft.CodeAnalysis.PublicApiAnalyzers` (`PublicAPI.Shipped.txt` / `PublicAPI.Unshipped.txt`); record new public symbols in `PublicAPI.Unshipped.txt` and move them to `PublicAPI.Shipped.txt` on release.
- Preserve NativeAOT and WebAssembly ILLink compatibility (`IsAotCompatible=true`, `AvaloniaUseCompiledBindingsByDefault=true`, `ILLinkTreatWarningsAsErrors=true` in the browser gallery). Avoid unannotated reflection and never use `[UnsafeAccessor]` or reflection against private Avalonia internals in library code.

## C# and AXAML Style

- Follow [`.editorconfig`](.editorconfig) (UTF-8, LF, 4-space C#, 2-space AXAML/XML/JSON/YAML, file-scoped namespaces, `_camelCase` private instance fields) and [`Settings.XamlStyler`](Settings.XamlStyler).
- Keep public API surfaces intentional: mark helpers `internal` unless they are explicitly part of the supported cross-package contract in `Vela.Avalonia.Primitives`, `Vela.Avalonia.Motion`, or `Vela.Avalonia.Tokens`.
- Prefer guard clauses and early returns over deep nesting.
- Avoid silently discarding failing async work (`_ = SomeAsync()`); handle or observe errors explicitly.
- Write code comments, XML documentation comments, technical docs, and commit messages in clear English. Keep gallery localization files (`Strings.en-US.axaml` and `Strings.zh-CN.axaml`) in sync when adding or changing gallery UI.
- Update [`docs/components.md`](docs/components.md) and both README files when adding public controls or changing setup contracts.

## Verification and Tests

- Build and run both test suites in `Release` mode before claiming completion:
  ```bash
  dotnet build Vela.Avalonia.slnx -c Release
  dotnet test tests/Vela.Avalonia.Tests/Vela.Avalonia.Tests.csproj -c Release --no-build
  dotnet test tests/Vela.Avalonia.HeadlessTests/Vela.Avalonia.HeadlessTests.csproj -c Release --no-build
  ```
- Maintain zero build warnings and zero errors across the solution.
- Add or update regression tests in `Vela.Avalonia.HeadlessTests` for behavioral changes touching control lifecycle (detach/reattach), memory leaks (`HeadlessLeakVerifier.AssertCollected`), IME preedit, validation, reduced motion, background/visibility suspension, or visual rendering.
- Keep unit tests in `Vela.Avalonia.Tests` fast and deterministic; note that Avalonia `ControlTheme` materialization with `Transitions` is UI-thread-affine (`Vela.Avalonia.Tests` uses sequential assembly collection behavior in `AssemblyInfo.cs`, while full UI tests belong in `Vela.Avalonia.HeadlessTests`).
