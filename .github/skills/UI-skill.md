---
name: windows-app-ui-design-review
description: Review and improve Windows app UI designs based on Windows App Design Guidelines, Fluent Design, WinUI, accessibility, responsive layout, and developer implementation readiness.
---

# Windows App UI Design Review Skill

## Purpose

Use this skill when designing, reviewing, or improving a Windows desktop application UI. The goal is to help the app feel native to Windows, align with Fluent Design, use WinUI patterns where appropriate, and remain accessible, responsive, and developer-friendly.

## When to use this skill

Use this skill for:
- Reviewing Windows App UI mockups, screenshots, wireframes, or design descriptions.
- Creating UI structure for a new Windows desktop app.
- Improving layout, navigation, controls, typography, icon usage, color, spacing, and accessibility.
- Converting rough product requirements into Windows-friendly UI guidance.
- Checking whether a design is suitable for WinUI, WPF modernization, Windows App SDK, or Fluent-based UI.

## Inputs expected from the user

Ask the user to provide one or more of the following if available:
- App purpose and target users.
- Main user scenarios.
- Screenshots, wireframes, or UI description.
- Target framework: WinUI 3, WPF, Windows Forms, .NET MAUI, React Native, Electron, or unknown.
- Target device profile: desktop, tablet, touch-enabled PC, high DPI monitor, or multi-window workflow.
- Accessibility or branding requirements.

Do not block if some inputs are missing. Make reasonable assumptions and state them clearly.

## Review dimensions

### 1. Windows-native experience

Check whether the UI feels natural on Windows:
- Uses familiar Windows navigation patterns.
- Uses predictable command placement.
- Avoids mobile-first layouts when desktop productivity is the main scenario.
- Supports keyboard and mouse workflows.
- Uses platform-consistent dialogs, menus, command bars, and status feedback.

### 2. Fluent Design alignment

Review the design against Fluent principles:
- Color supports hierarchy and meaning.
- Typography improves readability.
- Layout uses clear spacing, alignment, and visual grouping.
- Iconography is familiar and purposeful.
- Motion is used only to guide attention or provide feedback.
- Materials such as Mica or Acrylic are used only where they improve depth and focus.
- Elevation and geometry help users understand page structure.

### 3. Navigation structure

Evaluate whether the navigation is appropriate:
- NavigationView or left navigation is suitable for apps with multiple major sections.
- Tabs are suitable for parallel views within the same context.
- Breadcrumbs are suitable for hierarchical data or deep navigation.
- Dialogs are used for focused, short tasks only.
- Avoid unnecessary page transitions for high-frequency support or productivity workflows.

### 4. Layout and responsiveness

Check whether the layout works across window sizes:
- Content adapts to different window widths.
- Important controls remain visible.
- Scrolling is predictable.
- Dense information uses grouping, tables, split views, or master-detail layouts.
- The design avoids wasted space on large desktop screens.
- The design remains usable at high DPI and different scaling settings.

### 5. Controls and interaction

Recommend appropriate WinUI-style controls:
- Button for explicit actions.
- ToggleSwitch for immediate on/off state changes.
- CheckBox for independent multi-select options.
- RadioButtons for mutually exclusive options.
- ComboBox for compact single or multiple selection.
- ListView or GridView for collections.
- DataGrid or table-like layout for operational data.
- InfoBar for non-blocking status or warning messages.
- TeachingTip for contextual guidance.
- ProgressRing or ProgressBar for long-running actions.

### 6. Accessibility

Review accessibility requirements:
- Keyboard-only navigation works.
- Focus order is logical.
- Text has sufficient contrast.
- UI does not rely only on color to communicate state.
- Controls have accessible names.
- Icons include text labels where meaning may be unclear.
- Error messages are clear and close to the relevant field.
- Screen reader users can understand structure and status changes.

### 7. Content and wording

Check UI text quality:
- Labels are short and specific.
- Buttons use action verbs.
- Error messages explain what happened and how to fix it.
- Empty states tell users what to do next.
- Avoid internal engineering terms unless the target users are technical.
- Use consistent terminology across pages.

### 8. Developer handoff readiness

Check whether the design can be implemented cleanly:
- Components map to WinUI or Fluent controls.
- States are defined: default, hover, pressed, disabled, loading, error, empty.
- Responsive behavior is documented.
- Accessibility expectations are explicit.
- Theme behavior is defined for light, dark, and high contrast modes.
- Icons, spacing, typography, and colors come from design tokens or approved resources.

## Output format

Return the review in this format:

### UI Design Summary

Briefly summarize whether the current design is suitable for a Windows app.

### Strengths

List what already works well.

### Issues and Risks

Group issues by severity:
- Critical
- Important
- Nice to have

### Recommended Design Changes

Provide concrete changes:
- Layout
- Navigation
- Controls
- Visual hierarchy
- Accessibility
- Content wording

### Suggested WinUI / Fluent Mapping

Provide recommended controls or patterns.

### Developer Handoff Checklist

Provide a concise checklist the developer can use before implementation.

## Style requirements

- Be practical and direct.
- Prefer actionable UI changes over abstract design advice.
- If the user is building an internal Microsoft-style productivity tool, prioritize clarity, density, keyboard efficiency, and accessibility.
- If the user is building a customer-facing app, prioritize first-run clarity, visual polish, error recovery, and onboarding.
- Do not invent official requirements. Clearly mark suggestions as recommendations.