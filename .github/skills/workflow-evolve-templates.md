# Evolve Templates and Worked Examples

Load from `workflow-evolve.md` when creating/updating `evolve/state.md`, printing `/evolve status`, writing `evolve/inbox/` or `evolve/handoffs/`, launching a Builder, or hitting a safety stop. Rules live in `workflow-evolve.md`.

Copy the depth, not the content. Follow `tech-docs.md` § No history (zero dates, times, weekdays, or person/machine names).

## State (`evolve/state.md`)

```markdown
# State

Session: none
Position: profiles · slice-2-editors · Stage 4 · Step 2 of 3
Gates: spec, release
Builder: {cheaper model string as named by user}
Run: slice

## Packets

| Packet | Status | Cards | Depends on | Note |
|--------|--------|-------|------------|------|
| settings-root | accepted | 0 | — | commit: `evolve/settings-root/commit_message.md` |
| profiles | building | 1 (1 prov) | settings-root | — |
| placeholders | planned | 0 | profiles | — |
| export-xlsx | planned | 0 | — | — |
| frame-builder | on-hold (planned) | 0 | ../core-lib#frame-api | hold: waiting on API agreement |

## Queue (profiles)

- ✅ slice-1-folder — REQ-PROFILE-FOLDER, TEST-PROFILE-FOLDER
- 🚧 slice-2-editors — REQ-PROFILE-EDITORS, TEST-PROFILE-EDITORS — depends on slice-1-folder
- ⬜ slice-3-tooltips — REQ-PROFILE-TIPS, TEST-PROFILE-TIPS — depends on slice-2-editors

Batch: slices 1 · production lines ~240 · since last Release Gate
```

Per-packet ID files live at `evolve/<packet>/ids.txt` and per-packet slice queues live at `evolve/<packet>/queue.md`.

## Status view (`/evolve status`)

Read-only one-screen summary printed in chat (never edits files):

```markdown
# Evolve status

**Active:** `profiles` (building · `slice-2-editors` · Step 2 of 3) · **Session:** none · **Inbox:** 1 file (`evolve/inbox/export-csv-quoting.md`)

## Packets
| Packet | Status | Cards | Depends on | Note |
|--------|--------|-------|------------|------|
| settings-root | accepted ⚠️ commit needed | 0 | — | `evolve/settings-root/commit_message.md` |
| profiles | building | 1 (prov) | settings-root | — |
| placeholders | planned | 0 | profiles | — |
| export-xlsx | planned | 0 | — | — |
| frame-builder | on-hold (planned) | 0 | ../core-lib#frame-api (building) | hold: waiting on API agreement |

## Action needed
- **Commit now:** `settings-root` (`evolve/settings-root/commit_message.md` · paths: `evolve/settings-root/commit_paths.txt`). Reply `committed settings-root` after committing.
- **Open decision cards:**
  - `profiles`: **Allow relative paths in profile folder?** (`Built with: reject relative paths (provisional)` — blocks Release Gate)

## ReqTrace per packet (`reqtrace report --only @evolve/<packet>/ids.txt`)
- `settings-root`: 8 accepted (0 planned · 8 due) · 4/4 Met · 0 errors · 0 open gaps
- `profiles`: 12 accepted (4 planned · 8 due) · 2/6 Met · 2 errors (slice-2 tests in progress) · 4 open gaps (slice-3 planned)
- `placeholders`: 6 accepted (6 planned · 0 due) · 0/3 Met · 0 errors · 6 open gaps
- `export-xlsx`: 10 accepted (10 planned · 0 due) · 0/5 Met · 0 errors · 10 open gaps
- `frame-builder`: 24 accepted (24 planned · 0 due) · 0/12 Met · 0 errors · 24 open gaps
```

## Inbox drop-file (`evolve/inbox/<slug>.md`) and cross-repo handoff (`evolve/handoffs/<packet>_to_<target>.md`)

One unique file per dictation (safe even when another session is active):

```markdown
# Inbox — export-csv-quoting

**Target packet:** export-csv-quoting (new)
**From:** user during `profiles` build

> Exported CSV values with commas or quotes must be RFC 4180 escaped, and leading `=`, `+`, `-`, `@` must be prefixed so spreadsheets do not run formulas.
```

Outgoing cross-repo handoff (`evolve/handoffs/dotnet-profiles-folder_to_rust-settings.md` — drafted at Commit Stop as `accepted`, updated to `committed` on `committed dotnet-profiles-folder`, and survives deleting `evolve/dotnet-profiles-folder/`):

```markdown
# Handoff — rust-settings-spec

**Source:** `../app-dotnet#dotnet-profiles-folder` (`committed`)
**Deliver to:** `../app-rust/evolve/inbox/rust-settings-spec.md`

> Profiles now live exclusively under `profiles/<name>` with `.profiles.lock` at the settings root. Mirror `REQ-PROFILE-FOLDER` and the shared JSON fixtures from `fixtures/settings/`.
```

## Builder brief

```text
Build Step 3 of evolve/export/plans/plans_reject-duplicates.md. Read .github/copilot-instructions.md unless loaded.
Read from plan only: Summary/Context Anchor (Goal, Loaded skills, Topics, Assumptions), Target Solution, API and interfaces, Step 3, and cards named in Tests.
Load: tech-csharp.md, tech-test.md, tech-tunit.md, tech-docs.md.
Do: workflow-implement.md Stage 2 items Edit, Tests, Docs, Verify for Step 3a of 3a–3b only.
Write only: src/Export.cs, src/ExportError.cs, tests/Export.Tests/ExportTests.cs, README.md § Errors.
Read only: those files, architecture Overview, docs in Context, symbol definitions in How. Never explore the repo.
Edit: new file in one Write with doc comments; changed file in one Edit per region; one test class per Write.
Build and test: dotnet build tests/Export.Tests/Export.Tests.csproj -c Release, then
dotnet test --project tests/Export.Tests/Export.Tests.csproj -c Release --no-build --treenode-filter "/*/*/ExportTests/*".
One build per edit batch; never solution build. Format changed files once at end (tech-csharp.md § Line length and formatting).
Self-check: diff against How and After; fix every gap; list any remaining.
Stop: same error after 2 different remedies → report blocked with error lines. Never loop.
Never: spec/**, evolve/**, plan, other steps, altering card Content, git writes, unapproved host effects (tech-test.md § Host safety).
Card tests first: write, run, keep failure lines before production code.
Code tests after code: walk every added/changed member (tech-test.md § Code tests).
Decide no Decision-class point (Section 4.16): stop and report it.
Report: done | blocked — {reason} · model run on · builds/tests count · files changed · Verify command + last lines · red-run lines · Code tests ledger line · Sync check line · differences from How · unnamed user-visible behavior · domain facts · open questions.
```

## Safety stops (filled examples)

### 1. Commit Stop (Release Gate accepted)

Progress note:
```markdown
> ▶ **Evolve ✅** · settings-root · Commit Stop · 4/4 Met · left: commit by person
> **Done:** Clean-state checks passed (`dotnet test -c Release` · 42 pass; `reqtrace check --only @evolve/settings-root/ids.txt --results artifacts/trace-results` · 0 errors); accepted 4 entries; wrote `evolve/settings-root/commit_message.md` and `commit_paths.txt`
> **Next:** Commit listed paths and reply `committed settings-root` · **Waiting on you:** Commit `settings-root` · next stop: Commit Stop (now)
> **Slices:** ✅ slice-1-folder · ✅ slice-2-root
```

Chat stop message:
```text
Commit Stop — `settings-root` is `accepted`.
Commit message: `evolve/settings-root/commit_message.md` (mirrored to `commit_message.md`)
Paths to commit (`evolve/settings-root/commit_paths.txt`):
- `src/Settings/SettingsStorageLayout.cs`
- `tests/Settings.Tests/SettingsStorageLayoutTests.cs`
- `spec/requirements/settings.md`, `spec/tests/settings.md`, `spec/trace.lock`
- `docs/architecture.md`, `docs/decisions/settings-layout.md`
Commit now, then reply `committed settings-root` (marks committed and deletes `evolve/settings-root/`; any `evolve/handoffs/` file stays; if another packet also awaits commit, stage only this packet's `spec/trace.lock` hunks or commit `spec/trace.lock` with the last packet).
```

### 2. Uncommitted-packet guard

Progress note:
```markdown
> ▶ **Evolve ⚠️** · profiles · Stage 3 blocked · 0/6 Met · left: 3 slices
> **Done:** Checked `evolve/state.md` — `settings-root` is `accepted` but not yet `committed`
> **Next:** Commit `settings-root` first (reply `committed settings-root`), or explicitly say to proceed without committing · **Waiting on you:** Commit `settings-root` · next stop: Commit Stop (now)
```

### 3. Provisional decision hold at Release Gate

Decision card excerpt in `evolve/open.md`:
```markdown
### Q-PROFILE-RELATIVE-PATH — Allow relative paths in profile settings?
Packet: profiles · Status: waiting · Blocks: Release Gate of `profiles` · Continues: remaining slices of `profiles`
Built with: reject relative paths (provisional)
```

Progress note:
```markdown
> ▶ **Evolve ⚠️** · profiles · Release Gate held · 6/6 Met · left: 1 provisional decision
> **Done:** Built all 3 slices and wrote `evolve/profiles/briefing.md`; `accept` is blocked while provisional decision waits
> **Next:** Answer provisional card (choosing `reject relative paths` unblocks Commit Stop; another answer transitions `gate-release → building` and queues a rework slice) · **Waiting on you:** Allow relative paths in profile settings? · next stop: Release Gate (now)
```

### 4. Inbox drop during active build (or from a parallel session)

Progress note:
```markdown
> ▶ **Evolve 🚧** · profiles · slice-2-editors · Step 2 of 3 · 2/6 Met · left: 1 step, 1 slice
> **Done:** Saved new CSV-quoting request verbatim to `evolve/inbox/export-csv-quoting.md` without touching `spec/` or `evolve/state.md`
> **Next:** Finish Step 3 of `slice-2-editors`; intake `evolve/inbox/` at next slice boundary (or say "switch now") · **Waiting on you:** nothing · next stop: Release Gate after slice-3-tooltips
```

### 5. Active Session guard (non-dictation edit attempt)

Progress note:
```markdown
> ▶ **Evolve ⚠️** · Session conflict · stopped before editing `spec/` or `evolve/`
> **Done:** Found `Session: lead-profiles` active in `evolve/state.md`
> **Next:** Confirm whether that earlier session ended (clear and resume) or is still running (use a separate git worktree) · **Waiting on you:** Clear stale session or switch worktree? · next stop: Decision Gate (now)
```

### 6. Held packet and foreign cross-repo dependency

Progress note (`on-hold` skipped / reached by `Run: all`):
```markdown
> ▶ **Evolve ⚠️** · frame-builder · stopped (`on-hold (planned)` + foreign dependency)
> **Done:** Read `../core-lib/evolve/state.md` (read-only): `frame-api` is `building` (not `committed`); packet is also `on-hold (planned)` ("waiting on API agreement")
> **Next:** Commit `../core-lib#frame-api`, then reply `lift hold frame-builder` to restore `planned` · **Waiting on you:** Lift hold after foreign packet commits · next stop: Decision Gate (now)
```
