---
name: winui-app-architecture
description: "Use when: designing, reviewing, or refactoring WinUI 3 / Windows App SDK desktop app architecture, MVVM boundaries, dependency composition, and project layering. Keywords: WinUI, Windows App SDK, MVVM, App.xaml, MainWindow, ViewModel, dependency injection, architecture review."
---

# WinUI App Architecture Skill

Use this skill to review whether a WinUI 3 app has clean boundaries between UI, ViewModels, application services, infrastructure, and domain logic.

## Checklist

- UI files should only handle visual composition, event routing, and platform UI APIs.
- ViewModels should expose state and commands, not file format or media conversion internals.
- Core project should stay independent from WinUI, Windows App SDK, and file picker APIs.
- Infrastructure project should implement adapters for file system, image conversion, archive extraction, and external tools.
- App composition should avoid repeated manual construction as the dependency graph grows.
- Long-running work should not run on the UI thread.
- User-facing state should be observable and updated consistently.

## Review Questions

- Can Core be tested without starting the desktop app?
- Can conversion implementations be replaced without changing UI code?
- Is dependency construction still small enough to remain manual?
- Are platform APIs isolated to the App project?
- Are cancellation and progress part of the application boundary?

## Recommended Outputs

- Architecture risks ordered by impact.
- Suggested project boundary changes.
- Candidate refactors that reduce UI coupling.
- Validation commands to run after changes.