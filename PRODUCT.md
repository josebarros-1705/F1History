# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Stack

React + Vite + TypeScript (frontend, new `client/` app), consuming a .NET 10 Minimal API backend (Vertical Slice Architecture, EF Core + PostgreSQL). User-confirmed choice, not delegated.

## Users

F1 enthusiasts generally — from someone checking when the next race is and where the championship stands, through to deep-history researchers comparing eras, drivers, and stats across seasons. The current season is a legitimate entry point, not a lesser use case; history is what keeps people there.

## Product Purpose

F1Portal lets visitors browse Formula 1 data spanning the sport's full history (1950–present) alongside the current championship. It exists to make that browsing experience better than piecing it together from Wikipedia, F1.com, or StatsF1.

## Positioning

The differentiator is browsing/UX quality over the same underlying public data — not new data, new stats, or a unique dataset. A competitor could copy the data source; the bar is a meaningfully better way to move through it.

## Operating Context

A public read-only web app for now (no login/auth). Backend already has a working, real-data-backed vertical slice: `GET /api/drivers`, `GET /api/drivers/{driverId}`, and `POST /api/drivers/import` (pages through Jolpica-F1, the free community successor to the retired Ergast API, historical data from 1950 onward). Additional slices (races, standings, results, current-season/championship data) are planned but not yet built. Write/admin features and JWT auth are deferred to a later phase.

## Capabilities and Constraints

- Confirmed: read-only public browsing is the whole scope of the frontend through the first milestones (drivers list + detail, then the homepage).
- Confirmed: real data, not mock/placeholder — the Drivers slice already round-trips against Jolpica-F1's actual historical dataset (881 drivers imported and verified).
- Confirmed: *current* championship/standings data comes from Jolpica-F1 as well — calendar, session times, driver and constructor standings, and race winners are all available and verified against the live API (spec FPL-002). Track layout geometry is the one gap Jolpica does not cover; it comes from the MIT-licensed `bacinger/f1-circuits` GeoJSON dataset.
- Confirmed: the next slices are races, circuits, and standings, built together as the homepage's data layer (spec FPL-002). Data is imported into the project's own PostgreSQL on a schedule rather than proxied live.
- Undecided: scope/order of the slices after that (constructors, full results, a Tracks page, season browsing).

## Brand Commitments

Name: **F1Portal** (renamed from F1History mid-project specifically because the product covers both historical *and* current championship data, which the old name didn't capture). No logo, color, or other visual identity constraints exist yet — fully open for the frontend design work.

## Evidence on Hand

Real historical F1 driver data via the Jolpica-F1 API (`https://api.jolpi.ca/ergast/f1/`), already imported and serving from the project's own PostgreSQL database. No testimonials, customer data, or press — none should be fabricated.

Current-season data is verified available from the same API but not yet integrated: the calendar returns rounds with circuits, dates, UTC times and full session schedules; driver and constructor standings return positions, points and wins; and race winners are queryable per circuit across all history (1172 races, 78 circuits, 1163 winners recorded since 1950). Track outlines come from `bacinger/f1-circuits` (MIT, 40 circuits). Building on this is spec FPL-002.

## Product Principles

1. Real data only — no placeholder/mock content in shipped UI, ever.
2. Browsing experience is the product's actual differentiator — treat it as the thing worth the most craft, not an afterthought over the data.
3. Glanceable on arrival, deep on pursuit: a visitor should get the current state of the sport immediately, and every surface should offer a way further into the history behind it. Depth is the reward, not the entry fee.
4. Ship read-only public surfaces first; auth/write features are a deliberately separate, later phase.
