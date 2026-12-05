# Using reqtrace as an agent

`reqtrace` checks the links between requirements (`spec/requirements/`), test cards (`spec/tests/`), and tests. It reads files only (except `accept`, `due`, and `confirm`, which write `spec/trace.lock`); it builds nothing and runs nothing. Run it from anywhere inside the repository (`syntax` runs anywhere). Format of the spec: [`tech-spec.md`](../.github/skills/tech-spec.md). Setup, which command runs at which workflow moment, and what to do per finding: [`tech-reqtrace.md`](../.github/skills/tech-reqtrace.md).

Sync: [`tech-reqtrace.md`](../.github/skills/tech-reqtrace.md) restates the commands, exit codes, rules, and output for repositories that copy the kit without this file.

## Install

The NuGet package `ReqTrace` is a dotnet tool. It needs the .NET 10 SDK, also in a Rust or Python project.

```bash
dotnet new tool-manifest            # once per repository
dotnet tool install ReqTrace --version 0.3.0
dotnet tool run reqtrace check      # or: dotnet reqtrace check
```

In this repository, run the source instead: `dotnet run --project src/ReqTrace -c Release -- check`.

## Commands

```text
reqtrace [check] [--only <ID-or-AREA|@<file>>]... [--results <file-or-folder>] [--json]
reqtrace show <ID>
reqtrace report [--only <ID-or-AREA|@<file>>]...
reqtrace status [--only <ID-or-AREA|@<file>>]... [--open] [--json]
reqtrace accept [--only <ID-or-AREA|@<file>>]... [--planned] [--allow-gap "<reason>"]
reqtrace due --only <ID-or-AREA|@<file>>...
reqtrace confirm <TEST-ID> --note "<what was checked>"
reqtrace syntax [requirement|card|marker|ignore]
```

Exit codes: `0` no error · `1` at least one error · `2` usage or unreadable input. `--results` is relative to the repository root. `--only` accepts an entry ID (`REQ-…`/`TEST-…`), an exact area token (`EXPORT`), or `@<file>` (one selector per line; blank lines and `#` comments ignored).

| Command | Use it |
|---------|--------|
| `check` | After every change to the spec or to tests (`--only` checks one packet/scope without failing on outside errors) |
| `show` | Before changing a requirement or test: what depends on it |
| `report` | At a gate or status view: paste its output, never a summary of it (`--only` prints per-scope counts) |
| `status` | Inventory & progress view: overall/per-area counts and grouped open/to-do IDs (`--open` hides completed areas; `--json` for agent self-checks) |
| `accept` | Only after a person approved the state (`--only` updates only approved entries; `--planned` records approved specs not yet built) |
| `due` | When starting the build of a `planned` scope: moves entries from `planned` to `due` |
| `confirm` | After checking that a card still proves a changed requirement |
| `syntax` | After a form finding (F1–F5), or before writing the first entry: the expected form, also outside a repository |

## Three worked calls

```text
> reqtrace accept --only @evolve/charts/ids.txt --planned
Accepted 4 entries (planned).
Left out:
  REQ-PROFILES-FOLDER: new
Outside errors: 0 errors

> reqtrace due --only @evolve/profiles/ids.txt
Moved 3 entries to due.

> dotnet test --project src/App.Tests -c Release --report-trx --results-directory artifacts/trace-results
> reqtrace check --results artifacts/trace-results
Result: 0 errors · 4 open gaps
```

## Test markers

Each test that proves a card carries its ID, once. Production code never does.

```text
C#:     [Test, Property("Card", "TEST-AREA-TOPIC")]
Python: @pytest.mark.card("TEST-AREA-TOPIC")
Rust:   // card: TEST-AREA-TOPIC
```

## JSON output

`check --json` prints one object: `schemaVersion` (1), `evidenceChecked`, `hasAcceptedState`, optional `isScoped` (`true`) and `outsideErrors` (when `--only` is passed), `counts` (`requirements`, `testCards`, `markers`, `ignoredPaths`), and `findings`, each with `rule`, `severity` (`error` or `openGap`), `file`, `line`, `message`, `fix`.

`status --json` prints one object: `schemaVersion` (1), `hasAcceptedState`, `isScoped`, `openOnly`, `totals` (`requirements`, `active`, `proposed`, `retired`, `planned`, `due`, `unaccepted`, `met`, `unverified`, `failed`, `testCards`, `activeCards`, `doneCards`, `markedCards`, `errors`, `openGaps`), `areas[]` (same count fields plus `area`), and `open` (`unaccepted`, `planned`, `missingCard`, `missingMarker`, `unverified`, `failed`, `unconfirmed`).

## Rules

| Rule | Meaning |
|------|---------|
| F1–F5 | Form: unreadable line, malformed ID, missing field, bad value, file with no entry |
| L1–L7 | Links: duplicate, unknown requirement, unknown card, no card, marker without method, no marker, bad ignore entry |
| C1–C4 | Change: vanished entry, removed marker, card not confirmed, scope card proves new/changed out-of-scope requirement |
| E1–E4 | Evidence: not run, failed, stale result, ambiguous method |

For `planned` entries, `L4`, `L6`, and `E1`–`E3` are expected open gaps and never fail `check`. For `due` entries, `L4`, `L6`, and `E1`–`E4` are errors unless an open gap carries an accepted product-fact reason. Two failed attempts on one finding become a decision card.

## Accepted state

`spec/trace.lock` (`# reqtrace lock v2`) is the state a person accepted, as sorted tab-separated text (`Id`, `Hash`, `State`, `ProofState`, `GapReason`, `Marked`, `RequirementStamp`, `Note`, `Text`). Legacy `v1` locks from `0.1.0`/`0.2.0` read seamlessly as `due` without turning pre-existing gaps into errors. `accept` drops the gap reason of any gap that closed, and `report` lists only gaps that are still open. Never edit `spec/trace.lock` by hand.

## Ignoring a path

`spec/trace.ignore`, one per line, reason required: `path/inside/repo — reason`.
