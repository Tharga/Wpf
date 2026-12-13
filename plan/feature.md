# Feature: splash-delta-counter

## Goal
During a Velopack delta update the splash shows how many deltas are used and counts them as they
are processed: `(delta 1 of 2)` → `(delta 2 of 2)` on one line, then `Applying 2 deltas.`

## Source
GitHub issue Tharga/Wpf#87 — "Splash: count deltas as a Velopack delta update runs (delta 1 of 2,
then 2 of 2)". Requested by the owner 2026-12-13.

## What Velopack 1.2.161 allows
- `DownloadUpdatesAsync` reports one `int` 0–100; nothing says which delta.
- Deltas download in parallel (up to 4), then all are applied in one `Update.exe patch` run.
- On a failed delta apply Velopack falls back to downloading the full package.

So the counter moves as delta **downloads finish**; applying is a single step.

## Scope
1. **Counting source** — internal `IUpdateSource` decorator around the source `UpdateManager(string)`
   builds itself (`SimpleWebSource` for http/https, `SimpleFileSource` for a folder). It forwards
   both members and reports each finished `Delta` download (thread-safe count) and the start of a
   `Full` download.
2. **Message text** — `VelopackUpdateMessage` gains the delta-counter text,
   `version X (delta N of M)`, with N = finished + 1 capped at M, and `Applying M delta(s).`
   A single delta reads `(delta 1 of 1)`. Full updates keep `(full)`.
3. **Update one line in place** — `UpdateInfoEventArgs` gains a `ReplacesPrevious` flag (new
   constructor overload, existing constructor unchanged). The base service routes such messages to
   a new `ISplash.ReplaceLastInfo(string)`. Its default implementation calls `UpdateInfo`, so a
   custom `ISplash` still shows every message, as new lines. The built-in `Splash` replaces the
   last row.
4. **Wiring** — `VelopackApplicationUpdateStateService` builds the counting source, starts with
   `Downloading version X (delta 1 of M).`, updates it in place as deltas finish, adds
   `Applying M deltas.` when all are downloaded, and switches the line to `(full)` on a fallback.
5. **Docs** — README and `docs/articles/application-update.md` where they describe the update
   messages.

## Acceptance criteria
- [ ] With 2 deltas the splash reads `(delta 1 of 2)`, then `(delta 2 of 2)`, then
      `Applying 2 deltas.`, the counter on one line that updates rather than new rows.
- [ ] A single delta reads `(delta 1 of 1)`.
- [ ] A full update is unchanged: `(full)`.
- [ ] A fallback from deltas to the full package switches the text to `(full)`.
- [ ] Existing custom `ISplash` implementations and `UpdateInfoEventArgs` callers compile unchanged.
- [ ] Unit tests: message text, counting source (fake inner source), `ReplacesPrevious` routing.
- [ ] Full test suite passes on net10.0-windows and net11.0-windows.
- [ ] Docs updated (README + docs article).

## Done condition
All acceptance criteria met, branch pushed, user has tested a real delta update and confirmed, PR
opened after close-out. Issue #87 closed through the PR.
