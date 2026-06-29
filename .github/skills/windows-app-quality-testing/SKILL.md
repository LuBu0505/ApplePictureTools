---
name: windows-app-quality-testing
description: "Use when: planning or reviewing tests, diagnostics, build validation, CI checks, sample media assets, edge cases, and release readiness for a Windows desktop app. Keywords: tests, xUnit, diagnostics, CI, validation, sample files, release readiness, quality."
---

# Windows App Quality And Testing Skill

Use this skill to review whether the Windows desktop app has enough validation for the current risk level.

## Checklist

- Core and Infrastructure should have unit tests independent of WinUI.
- Conversion tests should include valid, invalid, partial, and duplicate-output cases.
- Real sample media should be handled carefully to avoid private data in the repository.
- UI behavior should have manual test steps until automated UI tests exist.
- Build validation should include Core, Infrastructure, tests, and WinUI App via Visual Studio MSBuild.
- Runtime prompts and missing dependency cases should be documented.
- Logs should avoid sensitive file paths unless the user opts in.
- Release readiness should include clean output, versioning, and install/run instructions.

## Review Questions

- Which critical paths are still only manually tested?
- Do tests cover failure messages, not just success paths?
- Can CI reproduce the same build commands as local development?
- Are sample assets safe to commit?
- Is there a smoke test for launching the built app?

## Recommended Outputs

- Missing test coverage by risk.
- Recommended validation commands.
- CI/build pipeline suggestions.
- Release checklist additions.