# Desktop UX and Liquid Glass-inspired design

Use WPF Fluent light/dark with optional system backdrop, softly tinted translucent navigation and compact overlays. Main reading surfaces use solid or nearly opaque fill for text clarity. Prototype system backdrop with Windows Desktop Window Manager interoperability on the target build. Ship a matching opaque theme for high contrast, unsupported materials, reduced transparency and battery-saving conditions. [Windows materials](https://learn.microsoft.com/en-us/windows/apps/develop/ui/materials)

## Foundations

- Use Segoe UI Variable where available, with Segoe UI fallback. Base 14–16 DIP, headings 24–28 DIP, tabular timer numerals where supported.
- Use an 8 DIP spacing grid with 4 DIP increments, 12 DIP card corners and restrained 1 DIP borders. Use theme resources for surfaces, text, focus outlines, accent and status colors.
- Keep blur to chrome and temporary overlays. Motion is short and optional. Use text or icon labels alongside status colors.
- Use keyboard tab order, visible focus, meaningful automation names, screen-reader announcements for state changes and numeric labels for timer phases. Check 100–200% scale, light/dark and high contrast; verify 4.5:1 normal text contrast.
- Use a compact left nav and one primary content pane. At narrow widths collapse navigation to labelled menu and stack secondary panels below the current task.

## Onboarding and screens

| View | Content and action | Empty or interrupted state |
|---|---|---|
| Guardian setup | Select subjects/languages, verify exam dates, configure Home-compatible study setup, run MCP diagnostic, configure backup | Resume from last saved step. Show logs with no student content. |
| Student welcome | Explain two notebooks, confirm setup, prompt first PDF upload in ChatGPT | Local companion opens with connection status and diagnostic instructions. |
| Now | Current paper/question, active/break timer, sync, pause/resume/end | Prompt upload or show saved checkpoint after reconnect. |
| Progress | Subjects, papers, subparts, guided and independent results, active/break time | Partial indexing displays confirmed rows and unreadable-page flags. |
| Revision | Chapters, canonical note, source counts, traps, page references, recall, gaps | Use explicit pending mapping and no-practice states. |
| Next | Resume, one suggestion, one short alternative, due retests | Explain previous checkpoint or offer another registered subject. |
| Mistakes | Error, missed rubric point, correction and fresh retest | Display uncertain marking and pending review. |
| Calendar | Verified personal schedule and countdown | Indicate missing official exam data. |
| Mocks | Select reserved paper, reading/write timer, submit, then review | Recover from restart by persisted deadline. Show missing resource route. |
| Guardian | Overview, eligibility checks, settings, backup/restore and policy | Require app-level Guardian authorization for protected writes and show reason for failed operations. |

UI differentiates loading, committed, stale/disconnected and failed. Show pending for local commands in flight and for tutor saves only when there is a signal of an in-flight operation. Before the MCP call reaches the service, ChatGPT owns the unsaved state. Present digital note save and handwriting confirmation separately.
