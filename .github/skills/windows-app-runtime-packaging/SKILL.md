---
name: windows-app-runtime-packaging
description: "Use when: configuring Windows App SDK, Windows App Runtime, WinUI packaging, MSIX/unpackaged deployment, bootstrapper behavior, runtime version upgrades, and Visual Studio MSBuild build issues. Keywords: Windows App Runtime, Windows App SDK, MSIX, unpackaged, bootstrapper, PriGen, MSBuild, packaging."
---

# Windows App Runtime And Packaging Skill

Use this skill to review build, runtime, and packaging decisions for Windows App SDK desktop apps.

## Checklist

- Windows App SDK package version should be explicit and documented.
- Runtime installation requirement should be clear for local development and users.
- Build commands should distinguish `dotnet build` from Visual Studio MSBuild when WinUI packaging tasks require it.
- App architecture should decide whether it is packaged, unpackaged, or self-contained.
- Output folders should not be overwritten while the app process is running.
- README should include build, run, and troubleshooting steps for runtime prompts.
- Future distribution path should identify MSIX, installer, Store, or unpackaged zip.

## Review Questions

- Does the app start on a clean machine with the documented runtime installed?
- Does the app need runtime self-install guidance or bootstrapper support?
- Are package versions aligned with Windows App Runtime prompts?
- Is `WindowsPackageType` intentional and documented?
- Is there a reproducible command for CI or local builds?

## Recommended Outputs

- Runtime dependency risks.
- Packaging strategy recommendation.
- Build command corrections.
- End-user installation notes.