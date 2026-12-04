# Contributing to LiteFinder

Thanks for your interest in LiteFinder.

## Development environment

- Windows 10 or 11
- .NET Framework 4.8
- PowerShell 5+
- No Visual Studio or third-party SDK is required

Build:

```powershell
.\build.ps1
```

The script uses the .NET Framework C# compiler that ships with Windows.

## Pull requests

1. Keep the change focused and describe the user-visible behavior.
2. Build locally with `.\build.ps1`.
3. Test the affected UI on a high-DPI display if possible.
4. Update `README.md` / `README.zh-CN.md` when behavior or shortcuts change.
5. Add an entry to `CHANGELOG.md` for user-visible changes.

## Code style

- C# 5 syntax (the project is built with the in-box .NET Framework compiler).
- Keep the UI custom-painted; do not introduce third-party UI frameworks.
- Prefer small, isolated helpers over large framework abstractions.
- Preserve portability: the app should remain a single executable.

## Localization

All user-visible strings go through `L.T(english, chinese)` or `L.F(englishFormat, chineseFormat, args)` in `src/L10n.cs`. English is the default language. Add both translations for any new string.

## Security and privacy

- Do not commit local paths, personal screenshots, configuration files, or build artifacts.
- Documentation screenshots must use synthetic demo data.
- Report security or privacy issues as described in `SECURITY.md`.

## License

By contributing, you agree that your contributions are licensed under the MIT License.