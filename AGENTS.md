# Project rules
- Read subtitle-resync-requirements.md before any work. It is the source of truth.
- Stack: C# on .NET 8+, WPF, strict MVVM (CommunityToolkit.Mvvm). No logic in code-behind.
- Solution layout: SubtitleResync.Core (parsing + time-transform logic, no UI dependency),
  SubtitleResync.App (WPF), SubtitleResync.Tests (xUnit).
- Core logic must be pure and unit-tested.
- Logging via Serilog to a rolling file. Never swallow exceptions silently.
- Files are read/written as UTF-8 (detect legacy encodings like Windows-1256 on read).
- After every task: run `dotnet build` and `dotnet test`, fix failures, then summarize changes.
- Do not add features that are not in the requirements file without asking.