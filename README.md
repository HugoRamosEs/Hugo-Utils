# Hugo-Utils

Everyday tools for Windows in the notification area: shutdown timer, No Idle, TP-Link Kasa plugs, system cleanup, AI chat cleanup, image converter, YouTube to MP3 and random picker.

Runs on 64-bit (x64) Windows 10 version 2004 or later and Windows 11, in English and Spanish.

## Install

Download one of these files from the [latest release](https://github.com/HugoRamosEs/Hugo-Utils/releases/latest):

- `Hugo-Utils-Setup.exe`: installer.
- `Hugo-Utils-Setup.zip`: the same installer inside a ZIP file.
- `Hugo-Utils-Portable.zip`: version that needs no installation. Extract it anywhere and open `Hugo-Utils.exe`. It saves its settings in its `Data` folder.

## Build and test

Prerequisites:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Only for the installer: Visual Studio with the **Desktop development with C++** workload, and [Inno Setup 6.7](https://jrsoftware.org/isinfo.php)

```powershell
dotnet run --project src/HugoUtils.App   # Open the app without installing it
dotnet test --solution HugoUtils.slnx    # Run the tests
./scripts/build.ps1                      # Create the installer and the portable version in artifacts
```

## Included programs

The app downloads nothing: these files are in `src/HugoUtils.Core/Binaries` and their versions change only when someone replaces them.

| File | Version | Origin |
|---|---|---|
| `Tools/yt-dlp.exe` | 2026.12.12 | [yt-dlp](https://github.com/yt-dlp/yt-dlp/releases) |
| `Tools/qjs.exe` | 0.19.0 | [QuickJS-ng](https://github.com/quickjs-ng/quickjs/releases), file `qjs-windows-x86_64.exe` |
| `libwebp.dll`, `libsharpyuv.dll` | 1.6.0 | [libwebp](https://storage.googleapis.com/downloads.webmproject.org/releases/webp/index.html), compiled from its source code |

To update one, replace the file and change its version here, in `THIRD-PARTY-NOTICES.txt` and in `AudioTests.cs`. If YouTube to MP3 stops working with every video, update `yt-dlp.exe`.

To compile libwebp, run this in the Visual Studio x64 command prompt:

```bat
nmake /f Makefile.vc CFG=release-dynamic RTLIBCFG=static OBJDIR=out ARCH=x64 out\release-dynamic\x64\lib\libwebp_dll.lib
```

## Release

New work goes to `develop`, where GitHub Actions builds and tests every push. To publish a version, update `Version` in `Directory.Build.props`, add its changes to [CHANGELOG.md](CHANGELOG.md) and merge `develop` into `main`: GitHub Actions creates the files, the tag and the release with those changes. Without a new version number, nothing is published.

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md). Pull requests go to `develop`.

## License

[MIT](LICENSE). The included libraries keep [their own licenses](THIRD-PARTY-NOTICES.txt).
