# ReqTrace — the Trace Check

Load with `tech-spec.md` on `/requirements`, `/plan`, `/implement`, `/review`, `/evolve`, and when `spec/trace.lock`, `spec/trace.ignore`, or `.config/dotnet-tools.json` is in scope.

`reqtrace` reads `spec/requirements/`, `spec/tests/`, C#/Python/Rust card markers, `spec/trace.lock`, and optional TRX files (read-only except `accept`, `due`, `confirm`; builds/runs nothing). Only new or changed entries fail; unchanged gaps are **open gaps** and never fail.

Sync: [`docs/agents.md`](https://github.com/DevAM/CopilotAIWorkflow/blob/main/docs/agents.md) (product reference for commands, rules, and output).

## Call form

Run `reqtrace <command>` from anywhere inside the repo (finds root via `spec/index.md`) using the first matching row:

| Repository | Call |
|------------|------|
| Holds `src/ReqTrace/ReqTrace.csproj` (kit repo) | `dotnet run --project src/ReqTrace -c Release -- <command>` |
| `.config/dotnet-tools.json` lists `reqtrace` | `dotnet tool run reqtrace <command>` |
| Neither | § Setup, then row above |

- Never pass `--no-build` to row 1 (breaks after clean/pack or runs stale build).
- On `Run "dotnet tool restore"`, run `dotnet tool restore` once and retry.
- `syntax` requires ≥ `0.2.0`; `--only`, `--planned`, `due`, `status`, and `C4` require ≥ `0.3.0`. On `Unknown option: --only` or `Unknown command: due`, upgrade the tool first (`dotnet tool update ReqTrace --version 0.3.0`).

## Setup

Once per repo (each step produces the trace after `→`):
1. `dotnet --version` → `10.0`+ (lower/missing: never install SDK; use § Without the tool).
2. Confirm `spec/index.md` exists (else run `/requirements` first; missing exits `2`).
3. Ask approval as a new dependency (Section 4.7): `ReqTrace`, exact version from `dotnet package search ReqTrace --exact-match` (minimum `0.3.0`), "checks that every requirement reaches a passing test", MIT, alternative "checks by search; weak models can miss broken links". If denied → § Without the tool.
4. If `.config/dotnet-tools.json` is missing → `dotnet new tool-manifest`.
5. `dotnet tool install ReqTrace --version <approved>` → manifest lists `reqtrace`.
6. `reqtrace check` → exit `0`/`1` + `No accepted state yet. Run accept to record the starting point.`
7. At next approval run first unscoped baseline: `reqtrace accept --planned` (or `reqtrace accept` when all existing areas are built), then `reqtrace due --only <AREA>` for built or active areas.
8. Add to run report **Needs you:** *"Commit `.config/dotnet-tools.json`, `spec/trace.lock`, and `spec/trace.ignore` (when present) with the change — or keep them git-ignored in a public clean-room repo (`tech-docs-templates.md` § `.gitignore`)."*

For a local `.nupkg` not yet on nuget.org, ask for its folder and add `--add-source <folder>` (in this repo: `artifacts/release`) to step 5; note in the run report that future `dotnet tool restore` needs it too.

## When to run what

| Moment | Run | Then |
|--------|-----|------|
| Before changing/retiring/merging `REQ-` or `TEST-` (`/requirements`, `/plan`) | `show <ID>` | Include every listed card/test in change, or stop |
| Before closing a step, stage, Spec delta, or review that edited `spec/` or tests (once, not per edit) | `check` (or `check --only @evolve/<packet>/ids.txt`) | Fix every Error (§ Findings) |
| Form finding (F1–F5) or first entry of fresh spec | `syntax <kind>` (`requirement`, `card`, `marker`, `ignore`) | Rewrite line in printed form |
| `/implement` step 9 & Stage 3; `/review` Tests (.NET); Commit Stop | Tests w/ TRX (§ Test evidence) + `check --results artifacts/trace-results` | Fix E1–E4 Errors |
| Spec delta (Spec Gate), `/evolve status`, briefing (Release Gate, `/implement` Stage 4) | `report` (or `report --only @evolve/<packet>/ids.txt`) | Paste unedited under `## Generated report` (`tech-reporting.md`) |
| Inventory / open-work check ("what is still open?") or agent self-check | `status [--only <scope>] [--open] [--json]` | Read per-area counts and grouped open/to-do IDs |
| `/review` Trace hunt | `report` | Run § Confirm per `Not confirmed yet` line |
| Spec approval (Spec Gate, Spec delta, plan) | Set entries `active`, then `accept --only <scope> --planned` | § Accept |
| Start building a `planned` slice (before Step 1 of that slice) | `due --only <slice REQ & TEST IDs>` | § Proof states (unstarted slices stay `planned`) |
| Release Gate accept or `/implement` user replies `accept` | `accept --only <scope>` | § Accept (records `due` + markers for `C2`, drops closed gap reasons) |

```text
Wrong: Plan wrote 3 cards; agent skips `check` because "tests come later".
Right: Run `check --only @evolve/<packet>/ids.txt`. Fix every structural Error now.
```

## Proof states

Every accepted entry in `spec/trace.lock` carries one proof state (`0.3.0`+):
- **`planned`:** approved requirement/card text whose build has not started yet. Missing cards (`L4`), missing marked tests (`L6`), and missing/failing/stale test evidence (`E1`–`E3`) are reported as **expected gaps**, never Errors. Structural, link, and change rules (`F1`–`F5`, `L1`–`L3`, `L5`, `L7`, `C1`–`C4`) still fail as Errors.
- **`due`:** active/built entry where `L4`, `L6`, and `E1`–`E4` are Errors. Legacy `0.2.0` lock rows default to `due`.
- Move a scope from `planned` to `due` when its build starts: `reqtrace due --only <ID-or-AREA|@<file>>...` (requires `--only`; refuses unaccepted or unknown entries).
- `reqtrace` knows no workflow: packet names and membership live in git-ignored `evolve/<packet>/ids.txt` (one ID or area per line; blank lines and `#` comments ignored) passed via `--only @<file>`. `spec/trace.lock` holds product facts only.

## Exit codes and output

| Exit | Means | Do |
|------|-------|----|
| `0` | 0 Errors in scope (open/expected gaps allowed) | Continue |
| `1` | ≥ 1 Error in scope (file, line, rule, `Fix:`) | § Findings |
| `2` | Invalid call/input (bad option, unknown/malformed `--only` or `@<file>`, `--only` without lock, missing `spec/index.md` or `--results`, invalid XML) | Fix call/file. ❗ Never count exit `2` as pass |

Use `check --json` when parsing programmatically (`schemaVersion`, `counts`, `findings[]`, plus `isScoped` and `outsideErrors` when `--only` is passed). `check --only <scope>` fails only on scope errors (including `C4`, global `L7`, unreadable lines in files holding a scope entry, and `C3` on cards proving a scope requirement) and prints outside error counts without failing on them. `report --only <scope>` prints per scope: accepted, new, changed, unconfirmed, `planned`/`due`, `Met`, `errors` (`Errors:` section), and open gaps with reasons.

## Findings

Follow `Fix:` while obeying every **Never**:

| Rule | Means | Do | Never |
|------|-------|----|-------|
| F1–F5 | Spec line/ID/field/value violates `tech-spec.md`, or empty file | Match `Fix:` or `syntax <kind>` | Delete text to silence |
| L1 | Duplicate ID | Keep older; give newer a fresh ID | Rename cited ID |
| L2 | Card proves missing/retired REQ | Update `Proves` to `Replaced by`, or retire card | Revive retired ID |
| L3 | Marker names missing/retired card | Fix typo (`Did you mean …`) or add card | Delete marker |
| L4 | Active `due` REQ lacks active card | Write card (`/plan`) | Set `Proof` ≠ `test` unapproved |
| L5 | No test method within 8 lines of marker | Move marker directly above test | — |
| L6 | Active `due` card lacks marked test | Write test for **Content** + marker | Mark unrelated test |
| L7 | Invalid `spec/trace.ignore` line | `path/inside/repo — reason` | Entry without reason |
| C1 | Accepted entry vanished | Restore, or move to `## Retired` + reason | Delete entry |
| C2 | Card lost last marked test | Restore test | Retire card to get green |
| C3 | Card's requirement wording changed | § Confirm | Confirm without reading |
| C4 | Scope card proves out-of-scope REQ with new/changed text | Include REQ after approval, or revert edit | Widen `--only` unapproved |
| E1 | `Met ✅` `due` test missing from TRX | Run test + pass fresh TRX | Untick `Met` if Done-when holds |
| E2 | `Met ✅` `due` test failed | Fix code (test changes only via card) | Weaken test |
| E3 | TRX older than marked test file | Re-run tests, then `check --results` | — |
| E4 | Same method name marked in 2 files | Rename one method | — |

- L4/L6 on unbuilt later steps/slices of a `due` packet are expected while building; zero may remain when the writing step or Closing Review finishes.
- ❗ Never edit or delete `spec/trace.lock` by hand (only `accept`, `due`, and `confirm` write it).
- ❗ Never move or add a marker to clear a finding (Section 4.5): a wrong marker passes tool checks and fails `/review` **Meaning** (`workflow-review.md` § Trace).
- Open and expected gaps never block. Two failed attempts on one finding → decision card (`tech-reporting.md`).

## Accept

Records the approved baseline (`0.3.0`+).
- ❗ Run only right after explicit human approval in this session (Spec Gate, Release Gate, Spec delta, plan, or `accept` reply to `/implement` run report). Questions, comments, or silence are never approval.
- Pass `--only <ID-or-AREA|@<file>>` (repeatable) naming **only** the approved packet's IDs or areas; unscoped `accept` is allowed only for a repository's first baseline (`--only` without an existing `spec/trace.lock` exits `2`). Never widen `--only` without approval.
- Every lock line outside scope stays byte for byte; out-of-scope entries never accepted get no line. After writing, `accept --only` lists every left-out entry with its kind of change (so forgotten IDs show at once) and drops gap reasons of closed gaps inside scope.
- Only scope errors block: errors on scope entries, `C3` on a card proving a scope requirement, `C4` on a scope card proving a new/changed outside requirement, unreadable lines in a file holding a scope entry, and `L7`.
- Pass `--planned` at Spec Gate when requirements are approved before build starts. For `due` entries with deferred proof (`L4`/`L6`), pass `--allow-gap "<product fact>"` (e.g. `"the export page is not built yet"` — never a plan, slice, gate, or `Q-*` ID; `tech-docs.md` § No history).
- New markers gain `C2` protection only after the next `accept`.

```text
> reqtrace accept --only @evolve/export/ids.txt --planned
Accepted 6 entries (planned). Left out: REQ-PROFILES-PATH (new).
> reqtrace due --only @evolve/export/ids.txt
Moved 6 entries to due.
> reqtrace accept --only @evolve/export/ids.txt
Accepted 6 entries (due).
Wrong: reqtrace accept --allow-gap "tests follow in slice 2"
Right: reqtrace accept --only EXPORT --allow-gap "the export page is not built yet"
```

## Parallel work

- **One `spec/`-editing session per working copy:** `evolve/state.md` `Session:` prevents two sessions from editing `spec/` or `evolve/` concurrently in one working copy. Parallel branches use separate git worktrees created by the person, each with its own `dotnet tool restore` and git-ignored `evolve/`.
- **After every merge touching `spec/`:** run `reqtrace check` and `reqtrace report`.
- **On a `spec/trace.lock` merge conflict:** never hand-edit the lock and never configure a git `union` merge driver (it keeps duplicate lines per ID). Restore the target branch's lock via `git show <target>:spec/trace.lock` + file-write tool, run `reqtrace check` and `reqtrace report`, confirm approval, then run one `reqtrace accept --only` per merged packet with its own proof state or product-fact gap reason.

## Confirm

For each `Not confirmed yet` card in `report` (C3):
1. Read `report` § `Changed` (old vs new wording; `Possibly weakened` flags lost strong words/changed numbers).
2. Read card **Content** and marked test (`show <TEST-ID>`).
3. Still proves new wording → `confirm <TEST-ID> --note "<what you checked>"`; else update card **Content** first, then test, then `check`.

```text
Right: reqtrace confirm TEST-EXPORT-NO-DUPLICATE --note "new wording adds message; test asserts 1 row + message"
Wrong: reqtrace confirm TEST-EXPORT-NO-DUPLICATE --note "ok"
```

❗ In a review, run `confirm` only in a session that did not write the change (`workflow-review.md` § Trace).

## Test evidence

`--results` reads `.trx` files (.NET only; folder = recursive, repo-relative); E1/E2 apply only to `Met ✅` `due` entries:

```bash
dotnet test --solution <Solution>.slnx -c Release --report-trx --results-directory artifacts/trace-results
reqtrace check --results artifacts/trace-results
```

- Run tests right before `check` (older TRX = E3).
- Pass `--report-trx --results-directory` with **no preceding `--`**: with `--`, .NET 10 SDK treats the directory as a project path, writes no TRX, and `check` reads stale files.
- Python/Rust: run `check` without `--results`; verify I7 from test output by search and note in run report.

## Ignoring a path

In `spec/trace.ignore`, add one line per non-test file holding marker text: `tests/fixtures/markers — sample files with marker text, not tests` (repo-relative; outside repo = L7).

## Without the tool

Without .NET 10 SDK or install approval, run all `tech-spec.md` integrity checks by search (never write a script) and add to run report **Not done:** *"reqtrace not available: integrity checks ran by search."*
