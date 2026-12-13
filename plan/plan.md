# Plan: splash-delta-counter

Branch: `feature/splash-delta-counter` (from `master` at bb1d4fb). Issue: Tharga/Wpf#87.

## Steps
- [x] 1. NuGet update — `chore(deps): nuget update` (31c169a). Same-major updates only: .NET 10
      references stay on 10.x (10.0.16) per the .NET 11 rule; net11 references 11.0.1, SourceLink
      11.0.101, test packages. 241 + 26 tests pass on both targets. Velopack 1.2.161 is current.
- [x] 2. Message text — `VelopackUpdateMessage` now has `UsesDeltas`, `BuildDelta` (N = finished + 1,
      capped), `BuildFull`, `BuildApplying`. The old `Build` became unused and was removed; its cases
      live on in the `UsesDeltas` theory (at-limit case added).
- [x] 3. Counting source — `DeltaCountingUpdateSource`: `Create` picks `SimpleWebSource` (http/https)
      or `SimpleFileSource`, as Velopack's private `CreateSimpleSource` does. Raises `DeltaDownloaded`
      under a lock so parallel downloads report 1, 2, 3 in order; a failed download is not counted;
      `FullDownloadStarted` before a full download. 9 tests with a mocked inner source.
- [x] 4. In-place line — `UpdateInfoEventArgs(message, replacesPrevious)` overload + `ReplacesPrevious`;
      `ISplash.ReplaceLastInfo` defaults to `UpdateInfo`; `Splash` replaces the last `Messages` row;
      routing extracted to `ApplicationUpdateStateServiceBase.ShowUpdateInfo` so it is testable;
      `OnUpdateInfoEvent` gained an optional `replacesPrevious`.
- [x] 5. Wired into `VelopackApplicationUpdateStateService`: counter replaces the line while deltas
      finish, `Applying N deltas.` as a new line when all are downloaded, `(full)` replaces the last
      line on a fallback. Only subscribed when deltas are used.
- [~] 6. Full test suite on both targets (263 Wpf + 26 License, both green); commit; push the branch
      for the user to test.
- [ ] 7. Close-out (after the user confirms): NuGet re-check, docs commit, close #87 via PR,
      archive this feature to the Plan directory, remove `plan/`.

## Notes
- Tests run from the test executables (`bin/Release/<tfm>/*.Tests.exe`): `global.json` opts into
  Microsoft.Testing.Platform, and `dotnet test` only reads it from the current folder.
- `ISplash.ReplaceLastInfo` defaults to `UpdateInfo` rather than a no-op (the issue suggested an
  empty body): a custom splash then still shows the counter, as extra lines, instead of missing it.

## Last session
2026-12-13: branch created, NuGet update committed, plan confirmed, steps 2–5 implemented and tested.
Next: user tests a real delta update from the pushed branch; then close-out (step 7). Not covered by
unit tests: the built-in `Splash` row replacement (a WPF window) — check it in the real update.
README + docs article need the new counter text at close-out.
