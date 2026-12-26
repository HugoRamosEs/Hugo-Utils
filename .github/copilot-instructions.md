# Hugo-Utils

Windows tray app in C# with .NET 10, WinUI 3 and Native AOT.

## Structure

- `src/HugoUtils.Core`: logic of each tool, without interface.
- `src/HugoUtils.App`: interface, with MVVM (CommunityToolkit.Mvvm) and dependency injection.
- `tests/HugoUtils.Core.Tests`: MSTest tests.
- `installer`: Inno Setup script.

## Rules

- Write code, comments and commit messages in English.
- Keep the build free of warnings. Fix the cause instead of suppressing the warning.
- Document types and members with a multi-line `<summary>` of one or two short lines, plus `<param>` and `<returns>`.
- Follow the Microsoft conventions and `.editorconfig`.
- Use only code compatible with Native AOT: no reflection, `{x:Bind}` instead of `{Binding}`, and source generators for JSON and P/Invoke.
- Use the Windows theme resources, so every page works in light and dark.
- Put each text in both `Strings/en` and `Strings/es`.
- Avoid new dependencies. Their versions go in `Directory.Packages.props`.

## Commands

- Run: `dotnet run --project src/HugoUtils.App`
- Test: `dotnet test --solution HugoUtils.slnx`
- Installer: `./scripts/build.ps1`
