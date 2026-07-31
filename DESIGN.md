---
name: F1Portal
description: A wired schematic for browsing F1 history — every fact a connection, never a boxed stat.
colors:
  bg: "#0a0a0a"
  text: "#f5f4ef"
  text-dim: "#8f8d84"
  text-faint: "#5c5b54"
  rule: "#2c2b26"
  rule-bright: "#46443c"
  signal-red: "#e10600"
  signal-amber: "#ffb800"
  signal-green: "#00d26a"
typography:
  label:
    fontFamily: "Archivo, system-ui, -apple-system, Segoe UI, sans-serif"
    fontSize: "0.75rem"
    fontWeight: 600
    letterSpacing: "0.08em"
  title:
    fontFamily: "Archivo, system-ui, -apple-system, Segoe UI, sans-serif"
    fontSize: "1.75rem"
    fontWeight: 800
    letterSpacing: "0.02em"
  body:
    fontFamily: "Archivo, system-ui, -apple-system, Segoe UI, sans-serif"
    fontSize: "1rem"
    fontWeight: 400
  data:
    fontFamily: "IBM Plex Mono, ui-monospace, SF Mono, monospace"
    fontVariationNumeric: "tabular-nums"
spacing:
  "1": "0.25rem"
  "2": "0.5rem"
  "3": "0.75rem"
  "4": "1rem"
  "6": "1.5rem"
  "8": "2rem"
  "12": "3rem"
components:
  pager-btn:
    backgroundColor: "transparent"
    textColor: "{colors.text}"
    padding: "{spacing.2} {spacing.4}"
  pager-btn-hover:
    textColor: "{colors.signal-red}"
  row-hover:
    backgroundColor: "color-mix(in srgb, {colors.signal-amber} 6%, transparent)"
---

# Design System: F1Portal

## Overview

**Creative North Star: "Signal Grid"**

F1Portal's driver archive borrows its visual grammar from two real F1 artifacts at once: the traffic-signal red/amber/green of the sport's own start lights, and the wiring-schematic precision of a timing-tower readout. The system refuses the generic sports-stats template — same-size avatar cards, colorful category badges, a hero metric up top — in favor of a flat, near-black instrument panel where every fact on a driver's page is drawn as a connection on a spine, not a box on a grid.

Color is disciplined to the point of austerity: red, amber, and green exist nowhere as decoration. They appear only to communicate state — a hovered row, an active connector, a live-status indicator — the same way a real signal light means nothing until something changes. At rest, the system is monochrome: paper-white text on flat black, with muted grays doing all the structural work.

**Key Characteristics:**
- Flat black base, zero shadows, zero glow — depth comes from rule-lines and contrast, never blur
- Signal red/amber/green reserved exclusively for interaction state, never for identity or decoration
- Monospace exclusively for data (codes, numbers, dates) — never as a "technical" costume
- Sharp corners throughout; the only circles in the system are schematic connector nodes

## Colors

Near-monochrome by design — the palette's discipline *is* the point.

### Primary
- **Signal Red** (`#e10600`): the loudest state color. Reserved for pagination hover and error text. Never used at rest.

### Secondary
- **Signal Amber** (`#ffb800`): the "current attention" state. Row hover, focused link, active wire connector.

### Tertiary
- **Signal Green** (`#00d26a`): reserved for a single, genuine system-status use — the "archive online" indicator dot beside the wordmark. Not reused elsewhere; introducing it as a second general-purpose accent would dilute its one honest meaning.

### Neutral
- **Void Black** (`#0a0a0a`): the only background. No raised surface, no card fill — the system has never needed one.
- **Paper** (`#f5f4ef`): primary text.
- **Dim** (`#8f8d84`): secondary text — labels, nationality column, back-links at rest. Passes 4.5:1+ against Void Black.
- **Faint** (`#5c5b54`): disabled-state text only (pagination boundaries). Below body-text contrast by design — disabled controls are exempt.
- **Rule** (`#2c2b26`) / **Rule Bright** (`#46443c`): the two hairline weights every divider and connector line is drawn from.

### Named Rules
**The State-Only Rule.** Red, amber, and green never appear on a page at rest. If a color shows without the user having done anything, it's a bug, not a feature.

## Typography

**Body/Label Font:** Archivo (with system-ui, -apple-system, Segoe UI fallback)
**Data Font:** IBM Plex Mono (with ui-monospace, SF Mono fallback)

**Character:** One geometric grotesk carries every heading, label, and paragraph — product UI doesn't need a display/body pairing. Plex Mono is reserved entirely for driver codes, car numbers, and dates, giving numeric data a technical, instrument-panel credibility the prose font doesn't have.

### Hierarchy
- **Title** (800, 1.75rem, uppercase, 0.02em tracking): page-level headings only ("Drivers").
- **Name** (500/800 mixed weight, 2rem): driver detail page's given/family name, family name bolder than given name.
- **Body** (400, 1rem): driver names in the roster, wire node values in prose form.
- **Data** (mono, 1rem, tabular-nums): codes, numbers, dates — anything measured or counted.
- **Label** (600, 0.75rem, 0.08em tracking, uppercase): column headers, field labels, button text.

### Named Rules
**The Measurement Rule.** Monospace marks a value as *measured* — a code, a count, a date. It never appears on prose just to look technical.

## Layout

Content is a single centered column (max-width 720–960px depending on page), not a multi-column dashboard — the archive is read one driver or one roster page at a time. Spacing runs on an 8-step rem scale (0.25rem–3rem); rhythm is generous between major sections (page padding 2rem desktop, 1rem mobile) and tight within a data row. Responsive behavior is structural: the roster table drops its nationality column below 640px rather than shrinking text, and the wire's field-label column narrows from 8rem to 6rem.

## Elevation & Depth

Flat, deliberately. There are no shadows anywhere in the system — not on hover, not on the reference-link box, not on the status dot. Depth is conveyed entirely through the rule-line hierarchy (`rule` vs. `rule-bright`) and through color-state changes on hover/focus. A colored glow was tried once on the status indicator during finish review and removed: on a black background, any blurred color shadow reads as generic AI-generated chrome, not as the system's own signal.

### Named Rules
**The Flat-By-Default Rule.** No box-shadow carries color, ever. Elevation state is communicated by border-color and background-tint changes only.

## Shapes

Rectilinear throughout — no border-radius on any container, button, or input. The two exceptions are the schematic connector dots (status indicator, wire nodes), which are perfect circles specifically because they represent a node on a wire, not a UI affordance being softened. A rounded corner anywhere else in this system is a mistake, not a variant.

## Components

### Buttons (pagination)
- **Shape:** sharp rectangle, 1px border (`rule-bright`)
- **Default:** transparent background, paper-white text
- **Hover:** border and text shift to Signal Red; disabled state drops to `text-faint` with no hover response
- **Icon:** drawn 1.5px-stroke SVG arrows (`ArrowLeftIcon`/`ArrowRightIcon`), never Unicode glyphs

### List rows (roster)
- **Style:** no card, no border box — a CSS-grid row separated only by a 1px `rule` bottom border
- **Hover/Focus:** bottom border shifts to Signal Amber, background tints 6% amber; focus-visible adds a 2px inset amber left-edge specifically as a keyboard indicator, not a decorative accent
- **Data alignment:** code and number columns are monospace and right-weighted for scannability; name column is the only proportional-width column

### Wire (driver detail's signature component)
- **Style:** a vertical 1px spine (`rule-bright`) with one connector node per fact (code, number, nationality, born); each node is a hollow circle (9px, `rule-bright` border) joined to its label by a horizontal 1px tick
- **Hover:** the node's connector line and dot fill Signal Amber — "current reaching a lamp"
- **Values:** always monospace; missing data renders as a plain hyphen (`-`), never an em dash, never blank

### Reference link
- **Style:** 1px `rule` border box, no fill
- **Hover:** border and text shift to Signal Red

### Photo frame (partial coverage — current-era drivers only)
- **Coverage rule:** real photography exists only for drivers active in the current season (sourced from an official, already-consistent headshot feed). Historical drivers render no frame, no placeholder, no empty gap — the two-column layout only activates when a photo exists.
- **Style:** fixed 200×240 frame (140×168 on mobile), `object-fit: cover` so source images of slightly different dimensions still land identically, 1px `rule` border, sharp corners — no exception to the Shapes system for photographic content.
- **Treatment:** full color, no filter. It's the one color-at-rest element in an otherwise monochrome system — a deliberate exception, not an oversight; a real photograph is source material, not a UI surface bound by the state-only color rule.
- **Layout:** two-column grid (`200px 1fr`) beside the wire on desktop; stacks to a single column, photo first, below 640px.

## Do's and Don'ts

### Do:
- **Do** keep red/amber/green exclusively tied to interaction or genuine system status — never decoration, never identity.
- **Do** use monospace only for codes, counts, and dates.
- **Do** render missing/null data as a plain hyphen (`-`).
- **Do** draw icons as 1.5px-stroke inline SVG, matching the wire motif's line weight.
- **Do** leave a fact's photo/media slot entirely absent when no real source exists — never a placeholder, silhouette, or generated stand-in standing in for a real photo.

### Don't:
- **Don't** add box-shadow of any color, blurred or not — flat depth only.
- **Don't** add border-radius to containers, buttons, or inputs — circles are reserved for schematic nodes only.
- **Don't** use Unicode arrows or emoji as icons.
- **Don't** reintroduce the em-dash as an empty-value placeholder — a plain hyphen reads the same without tripping AI-cadence heuristics at scale (881 rows of "—" is a real tell, not a style).
- **Don't** apply decorative filters (sepia, duotone, tint) to driver photos — full color, unfiltered, is the standard.
