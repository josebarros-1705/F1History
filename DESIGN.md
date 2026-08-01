---
name: F1Portal
description: A quiet reference archive for F1 history — plain surfaces, one accent, and motion that only ever confirms what just happened.
colors:
  bg: "#fbfbfa"
  surface: "#ffffff"
  surface-hover: "#f4f4f2"
  text: "#16161a"
  text-muted: "#6b6b73"
  text-subtle: "#9a9aa2"
  border: "#e7e6e3"
  border-strong: "#d4d3cf"
  accent: "#c8102e"
  accent-hover: "#a30d25"
  skeleton: "#eeedea"
  skeleton-sheen: "#f8f8f6"
  dark-bg: "#121215"
  dark-surface: "#191920"
  dark-surface-hover: "#20202a"
  dark-text: "#f2f2f0"
  dark-text-muted: "#a1a1aa"
  dark-text-subtle: "#75757e"
  dark-border: "#26262e"
  dark-border-strong: "#383842"
  dark-accent: "#ff4d5e"
  dark-accent-hover: "#ff7280"
  dark-skeleton: "#202028"
  dark-skeleton-sheen: "#2a2a34"
typography:
  heading:
    fontFamily: "Inter, system-ui, -apple-system, Segoe UI, sans-serif"
    fontSize: "2rem"
    fontWeight: 700
    letterSpacing: "-0.03em"
  body:
    fontFamily: "Inter, system-ui, -apple-system, Segoe UI, sans-serif"
    fontSize: "0.9375rem"
    fontWeight: 400
  data:
    fontFamily: "IBM Plex Mono, ui-monospace, SF Mono, monospace"
    fontVariationNumeric: "tabular-nums"
  scale:
    display: "2rem"
    title: "1.625rem"
    subtitle: "1.375rem"
    lead: "1.0625rem"
    body: "0.9375rem"
    compact: "0.875rem"
    label: "0.8125rem"
    meta: "0.75rem"
spacing:
  "1": "0.25rem"
  "2": "0.5rem"
  "3": "0.75rem"
  "4": "1rem"
  "5": "1.25rem"
  "6": "1.5rem"
  "8": "2rem"
  "10": "2.5rem"
  "12": "3rem"
  "16": "4rem"
rounded:
  sm: "6px"
  md: "10px"
  lg: "14px"
components:
  row-link:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.text}"
    padding: "{spacing.3} {spacing.5}"
  row-link-hover:
    backgroundColor: "{colors.surface-hover}"
  pager-btn:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.text}"
    rounded: "{rounded.sm}"
    padding: "{spacing.2} {spacing.4}"
  pager-btn-hover:
    backgroundColor: "{colors.surface-hover}"
  theme-toggle:
    backgroundColor: "transparent"
    textColor: "{colors.text-muted}"
    height: "34px"
    width: "34px"
  reference-link:
    backgroundColor: "{colors.surface}"
    textColor: "{colors.text}"
    rounded: "{rounded.sm}"
    padding: "{spacing.3} {spacing.4}"
---

# Design System: F1Portal

## Overview

**Creative North Star: "Quiet Reference"**

F1Portal is a reference archive, and it should feel like one: a calm reading surface,
generous spacing, and type doing nearly all the work. The previous system ("Signal Grid")
borrowed the vocabulary of a pit-wall telemetry readout — pure black, neon red/amber/green
state colours, uppercase tracked labels, a schematic "wire" connecting each fact. That
vocabulary reads as a racing game HUD rather than as a reference tool, and it was replaced
wholesale.

The replacement earns its polish through restraint and motion instead of through chrome.
There is one accent colour, used sparingly. There are no neon state colours. Nothing is
uppercase-tracked. What makes it feel finished is that every change of state — a hover, a
page load, a theme flip — is *eased* rather than switched.

**Key Characteristics:**
- Two fully-tuned themes (light default, dark counterpart), driven by `[data-theme]` on `<html>`
- One accent red, used for links, focus, and the wordmark — never as decoration or fill
- Sentence case everywhere; monospace reserved for codes, numbers, and identifiers
- Soft rounding (6–14px) and hairline borders; a single very soft shadow, only under photos

## Themes

Both themes are complete, first-class palettes — the dark one is not a filter over the light
one. Tokens are declared twice, under `:root[data-theme='light']` and `:root[data-theme='dark']`,
and every component reads tokens only. No component hard-codes a colour.

**Resolution order:** a stored choice in `localStorage['f1portal-theme']` wins; otherwise the
OS `prefers-color-scheme` decides. An inline script in `index.html` stamps `data-theme` before
first paint so a dark-mode visitor never sees a white flash. The app keeps following the OS
until the user pins a theme with the toggle.

### Named Rules
**The Pre-Paint Rule.** The theme must be resolved in `index.html`, not in React. Any theme
decision that waits for hydration is a visible flash, which is the one unforgivable defect in
a two-theme system.

**The Token-Only Rule.** A component that hard-codes a hex value is broken in one of the two
themes by definition.

## Colors

### Accent
- **Light `#c8102e` / Dark `#ff4d5e`** — one racing red per theme, chosen for contrast against
  its own background rather than for brand consistency across the two. It appears on the `F1`
  wordmark, focus rings, the row hover edge, and error text. Nothing else.

### Neutral
Six neutrals per theme carry everything else: `bg`, `surface`, `surface-hover`, and three text
weights (`text`, `text-muted`, `text-subtle`) plus two border weights (`border`, `border-strong`).
Structure comes from these, never from colour.

### Named Rules
**The One-Accent Rule.** There is no secondary or tertiary accent. If something needs to stand
out and red is already taken, it needs hierarchy — size, weight, or space — not another hue.

## Typography

**UI Font:** Inter (system-ui fallback stack)
**Data Font:** IBM Plex Mono

Inter carries every heading, label, and paragraph in sentence case. Headings run tight
(`-0.03em`) at 700; body sits at 0.9375rem. Plex Mono is reserved for driver codes, car
numbers, and slug identifiers — anything that is a code rather than a word.

The ramp has eight steps, from `display` (2rem) down to `meta` (0.75rem) — see
`typography.scale` above. Everything below `body` is supporting text: `compact` for dense
rows, `label` for section labels, `meta` for timestamps, coordinates, and round numbers.
Sizes off this ramp are a design decision, not a convenience; add a step rather than
inventing a one-off value.

### Named Rules
**The Sentence-Case Rule.** No uppercase-with-tracking labels. `DRIVER ARCHIVE — 1950–PRESENT`
is costume; "Driver archive" is a label.

**The Measurement Rule.** Monospace marks a value as a *code or count*. It never appears on
prose to look technical.

## Layout

A single centred column under a sticky, blur-backed header. One `--shell` width (760px) is
shared by the header and every page, so the wordmark, the page heading, and the table's left
edge all sit on the same line — a header wider than its content reads as a misalignment, not
as breathing room.

The homepage is the sole exception: three columns cannot live in 760px, so it uses
`--shell-wide` — full width, with `--space-8` gutters. A boxed three-column layout leaves
the rails stranded in the middle of a wide display, which reads as an unfinished page rather
than a considered measure. Width goes to the centre panel: the rails are sized to their
content (17rem calendar, 21rem standings) and only the race panel grows.

The alignment rule still holds — the header adopts the wide measure on that route, sharing
the same `--space-8` gutter, so the wordmark stays on the content's left edge. Any future
page needing the wide measure widens the header the same way; two measures is the limit, and
a third would mean the layout system, not the page, needs rethinking. Spacing runs a 10-step rem scale. The roster is a bordered, rounded table
whose rows are separated by hairlines; below 640px it drops the nationality column and the
hover chevron rather than shrinking type.

### Named Rules
**The Shared-Shell Rule.** Header and page content read from `--shell`. A page that sets its
own max-width breaks alignment with the wordmark above it.

**The Capped-Column Rule.** Data columns are capped (`minmax(7rem, 17rem)` on the driver name)
rather than left as bare `1fr`. An unbounded `1fr` strands the next column against the far
edge and opens a dead gap mid-row at desktop widths.

## Elevation & Depth

Almost flat. `--shadow-sm` appears under the driver photo frame and nowhere else; `--shadow`
is defined but currently unused. Depth is otherwise carried by `surface` sitting one step off
`bg`, plus hairline borders.

## Shapes

Gently rounded: 6px on controls, 10px on containers, 14px reserved for larger panels. The
theme toggle is a circle. This is a deliberate reversal of the old system's zero-radius rule —
sharp corners on a black field were part of what read as "HUD".

## Motion

Motion is the main source of polish, and it is strictly confirmatory — it shows what changed,
never decorates. Two easings and three durations cover everything.

- **`--ease-out` `cubic-bezier(0.16, 1, 0.3, 1)`** — decelerates hard, so a 200ms move reads as
  *settled* rather than *stopped*. Used for anything that travels.
- **`--ease` `cubic-bezier(0.4, 0, 0.2, 1)`** — colour and opacity changes.
- **140ms / 220ms / 380ms** — hover feedback / state change / entrance.

**Where motion appears:**
- **Entrance:** content fades and rises 8px. Roster rows stagger at 22ms each, capped at 400ms
  total so page 18 doesn't animate slower than page 1. Detail facts stagger at 55ms.
- **Loading:** shimmering skeleton rows in the real row geometry — never a spinner, never a
  layout jump when data lands.
- **Hover:** row background tint plus a 2px accent edge that scales in from the centre, and a
  chevron that slides 4px into place.
- **Theme flip:** the global colour transition is switched on only for the 260ms of the flip
  (via a `.theme-switching` class on `<html>`), so hovers stay instant the rest of the time.
  The toggle's sun and moon share one grid cell and rotate through each other.
- **Photos:** fade up from a skeleton-coloured frame on load, scaling 1.04 → 1.

### Named Rules
**The Confirmation Rule.** Every animation answers "what just changed?". Motion with no state
change behind it — a looping accent, a decorative drift — does not belong.

**The Capped-Stagger Rule.** Any staggered list must cap its total delay. Per-item delay
without a ceiling makes long lists feel broken.

**The Reduced-Motion Rule.** `prefers-reduced-motion: reduce` collapses every duration to
0.01ms globally, and the theme flip skips its transition class entirely. All of it must remain
fully usable with motion off.

## Components

### Roster table
Bordered, rounded, `surface`-filled container clipping hairline-separated rows. Grid columns:
code / name / nationality / number / chevron. Family name at 600, given name at 400 — the
scannable token is bolder. Focus uses an inset outline because the container clips its corners.

### Pagination
Two bordered buttons with chevrons and a "Page *n* of *n*" status between them. Buttons scale
to 0.97 on press. Hidden entirely when there is only one page.

### Driver detail
Photo (when one exists) beside a heading block; facts below as a `<dl>` of hairline-separated
label/value rows. The old schematic "wire" with connector nodes is gone.

### Photo frame
112×134 (88×106 mobile), `object-fit: cover`, 10px radius, `--shadow-sm`. Coverage is partial
by design — only current-era drivers have an OpenF1 headshot. Historical drivers render **no
frame and no placeholder**; the header collapses to one column.

### Theme toggle
34px circular button in the header. Sun and moon occupy the same grid cell and swap by rotating
90° through each other with a scale, so the button never reflows.

## Do's and Don'ts

### Do:
- **Do** read colours from tokens so both themes stay correct.
- **Do** cap staggered animation delays.
- **Do** use skeletons shaped like the real content, never spinners.
- **Do** render missing data as an em dash (`—`).
- **Do** leave a photo slot entirely absent when no real source exists — no placeholder, no
  silhouette, no generated stand-in.

### Don't:
- **Don't** introduce a second accent colour.
- **Don't** use uppercase tracked labels.
- **Don't** animate anything that isn't confirming a state change.
- **Don't** resolve the theme in React — it must be settled before first paint.
- **Don't** reintroduce pure black (`#000`–`#0a0a0a`) as the dark background; `#121215` with a
  lifted `surface` is what keeps the dark theme from reading as a game HUD.
