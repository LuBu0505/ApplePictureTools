---
name: winui-user-experience
description: "Use when: reviewing WinUI 3 desktop UX, task lists, file import flows, conversion progress, error messages, accessibility, localization, and Windows-native interaction patterns. Keywords: WinUI UX, accessibility, progress, error messages, localization, task list, file picker, drag and drop."
---

# WinUI User Experience Skill

Use this skill to review whether the Windows desktop UI is understandable, resilient, accessible, and efficient for batch media conversion workflows.

## Checklist

- Main screen should make the primary workflow immediately available.
- Buttons should have clear enabled/disabled states during conversion.
- Batch task list should show file name, type, status, output path, and failure reason.
- Long paths should be readable through tooltips, wrapping, or copy affordances.
- Conversion progress should include total, success, failed, skipped, and active counts.
- Errors should be written for ordinary users, not just developers.
- The UI should expose output folder opening once conversion succeeds.
- Drag-and-drop should be considered for file and folder import.
- Strings should be ready for localization if Chinese and English are expected.
- Accessibility should cover keyboard navigation, readable contrast, and screen reader labels.

## Review Questions

- Can the user tell what to do without reading documentation?
- Can the user recover from partial failures?
- Does the UI remain responsive while converting many files?
- Does the app make it obvious that original files are preserved?
- Are warnings distinguishable from hard failures?

## Recommended Outputs

- UX gaps ordered by user impact.
- UI state improvements.
- Suggested control changes.
- Accessibility and localization follow-ups.