# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Stack

React + Vite + TypeScript (frontend, new `client/` app), consuming a .NET 10 Minimal API backend (Vertical Slice Architecture, EF Core + PostgreSQL). User-confirmed choice, not delegated.

## Users

Deep-history F1 researchers and enthusiasts — visitors who want to explore decades of Formula 1 history in depth: comparing eras, drivers, and stats across seasons, not just a single quick lookup.

## Product Purpose

F1Portal lets visitors browse Formula 1 data spanning the sport's full history (1950–present) alongside the current championship. It exists to make that browsing experience better than piecing it together from Wikipedia, F1.com, or StatsF1.

## Positioning

The differentiator is browsing/UX quality over the same underlying public data — not new data, new stats, or a unique dataset. A competitor could copy the data source; the bar is a meaningfully better way to move through it.

## Operating Context

A public read-only web app for now (no login/auth). Backend already has a working, real-data-backed vertical slice: `GET /api/drivers`, `GET /api/drivers/{driverId}`, and `POST /api/drivers/import` (pages through Jolpica-F1, the free community successor to the retired Ergast API, historical data from 1950 onward). Additional slices (races, standings, results, current-season/championship data) are planned but not yet built. Write/admin features and JWT auth are deferred to a later phase.

## Capabilities and Constraints

- Confirmed: read-only public browsing is the whole scope of the first frontend milestone (drivers list + detail).
- Confirmed: real data, not mock/placeholder — the Drivers slice already round-trips against Jolpica-F1's actual historical dataset (881 drivers imported and verified).
- Undecided: the data source and shape for *current* championship/standings data (not yet built on the backend).
- Undecided: exact scope/order of remaining slices (races, constructors, standings, results).

## Brand Commitments

Name: **F1Portal** (renamed from F1History mid-project specifically because the product covers both historical *and* current championship data, which the old name didn't capture). No logo, color, or other visual identity constraints exist yet — fully open for the frontend design work.

## Evidence on Hand

Real historical F1 driver data via the Jolpica-F1 API (`https://api.jolpi.ca/ergast/f1/`), already imported and serving from the project's own PostgreSQL database. No testimonials, customer data, or press — none should be fabricated. No current-season/live data source integrated yet.

## Product Principles

1. Real data only — no placeholder/mock content in shipped UI, ever.
2. Browsing experience is the product's actual differentiator — treat it as the thing worth the most craft, not an afterthought over the data.
3. Depth-first: design for a visitor exploring history across eras/seasons, not just a single glanceable stat.
4. Ship read-only public surfaces first; auth/write features are a deliberately separate, later phase.
