# Apple Picture Tools

Apple Picture Tools is a Windows desktop app for batch importing iPhone `.heic` and `.livp` files, identifying their formats, and converting them into Windows-friendly outputs.

Author: 编码者卢布

GitHub: https://github.com/LuBu0505

Repository: https://github.com/LuBu0505/ApplePictureTools

## Version 1 Scope

- WinUI 3 desktop app shell.
- Windows App SDK / Windows App Runtime 2.2.0.
- App icon and in-app developer contact page.
- Feedback page that opens prefilled GitHub Issues.
- Advanced Features page for the next feature wave.
- Batch file and folder import.
- HEIC/HEIF/LIVP format detection.
- HEIC/HEIF to JPG or PNG conversion through Magick.NET.
- LIVP extraction for image and MOV/MP4 video entries.
- Real conversion orchestration with per-file status, output paths, and failure messages.
- Unit tests for scanning, detection, output paths, LIVP extraction, and conversion orchestration.

MOV to MP4 transcoding is not enabled yet; the current implementation copies extracted `.mov` or `.mp4` video files to the output directory.

HEIC/HEIF detection validates the file header before conversion. Files with a supported extension but invalid HEIF content are skipped as unsupported instead of being passed into conversion.

Advanced feature development has started. The first enabled slice is selectable image output format (`JPG` or `PNG`). The app also includes an Advanced Features page listing planned work for image editing, cloud sync, direct iPhone import, MOV/HEVC transcoding parameters, Live Photo recomposition, and Microsoft Store packaging.

Current advanced slices:

- Image rotation and text watermark for exported images.
- Local cloud sync import from known OneDrive / iCloud Drive folders.
- Windows mobile device settings entry for iPhone import setup.
- MOV/HEVC transcoding parameter model and UI entry.
- Live Photo output mode model and UI entry.

Feedback:

- The app includes a Feedback page that opens a prefilled issue at `https://github.com/LuBu0505/ApplePictureTools/issues/new`.
- Unhandled app errors show a crash dialog with a direct Feedback button.
- GitHub may require the user to sign in before confirming issue submission.

## Build

For a full local validation build, run:

```powershell
.\build.ps1
```

The script runs the Core test suite, stops any running app process to avoid locked output files, and builds the WinUI app with Visual Studio MSBuild.

To build only the non-UI projects:

```powershell
dotnet build src\ApplePictureTools.Core\ApplePictureTools.Core.csproj
dotnet build src\ApplePictureTools.Infrastructure\ApplePictureTools.Infrastructure.csproj
```

The WinUI 3 app currently requires Visual Studio MSBuild because plain `dotnet build` may not include the Windows App SDK PriGen packaging tasks:

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Main\MSBuild\Current\Bin\MSBuild.exe" src\ApplePictureTools.App\ApplePictureTools.App.csproj /restore /p:Configuration=Debug /p:Platform=x64 /m
```

The app uses `Microsoft.WindowsAppSDK` 2.2.0 and runs unpackaged (`WindowsPackageType=None`). A machine that runs the built app must have Windows App Runtime 2.2 installed.

## Run

After building the WinUI app with Visual Studio MSBuild, run:

```powershell
Start-Process .\src\ApplePictureTools.App\bin\x64\Debug\net8.0-windows10.0.19041.0\ApplePictureTools.App.exe
```

Or launch the executable directly from File Explorer:

```text
src\ApplePictureTools.App\bin\x64\Debug\net8.0-windows10.0.19041.0\ApplePictureTools.App.exe
```

## Test

```powershell
dotnet test tests\ApplePictureTools.Core.Tests\ApplePictureTools.Core.Tests.csproj
```

## Documentation

- [Requirements Specification](docs/requirements-specification.md)
- [Technical Design](docs/technical-design.md)