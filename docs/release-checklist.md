# Release Checklist

Use this checklist before publishing Apple Picture Tools as a zip, installer, MSIX package, or Microsoft Store submission.

## 1. Code And Version

- Confirm release branch is clean.
- Confirm version number is updated.
- Confirm app name, author, icon, repository URL, and contact page are correct.
- Confirm README and Store listing describe current behavior.
- Confirm privacy policy is up to date.

## 2. Build Validation

```powershell
.\build.ps1 -Configuration Release -Platform x64
```

Expected result:

- Core tests pass.
- Infrastructure tests pass.
- WinUI App builds with Visual Studio MSBuild.

## 3. Manual Smoke Test

- Launch the Release app.
- Add individual `.heic` / `.heif` files.
- Add a folder and verify subfolders are included by default.
- Select an output folder.
- Convert to JPG.
- Convert to PNG.
- Enable watermark and verify exported image.
- Import `.livp` and verify image/video extraction.
- If FFmpeg is installed, enable MOV to MP4 and verify `.mp4` output.
- Click file name and verify the output folder opens.
- Confirm success/failed/skipped counts and progress UI.
- Open Feedback page and verify GitHub Issue prefill opens.

## 4. Dependency Check

- Windows App Runtime 2.2 installed on test machine.
- FFmpeg installed and available in PATH if MOV to MP4 is advertised for the release.
- App starts after reboot.

## 5. Store-Specific Check

- MSIX package generated.
- Version number increased.
- Windows App Certification Kit passed.
- Store screenshots do not include private data.
- Store listing text reviewed.
- Privacy policy URL is accessible.
- Support URL points to GitHub Issues.

## 6. Distribution Artifacts

Prepare one or more artifacts:

- Zip of Release output folder.
- Installer exe from Inno Setup or MSI from WiX.
- `.msixupload` for Microsoft Store.

## 7. Post-Release

- Create GitHub release notes.
- Attach zip or installer if distributing through GitHub Releases.
- Confirm download and launch on a clean Windows machine.
- Monitor GitHub Issues for crash reports and user feedback.