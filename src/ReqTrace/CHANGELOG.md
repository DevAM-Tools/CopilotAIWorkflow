# ReqTrace changelog

All notable changes to the **ReqTrace** dotnet tool are documented here.
Repository-wide and agent-workflow notes live in the root [CHANGELOG.md](../../CHANGELOG.md).

## 0.3.0

### New

- **Scoped `--only <ID-or-AREA|@<file>>` (repeatable)** across `accept`, `due`, `check`, and `report`. Accepts exact entry IDs (`REQ-…`/`TEST-…`), exact area tokens (`EXPORT`), or `@<file>` ID lists (one selector per line; blank lines and `#` comments ignored).
- **Scoped `accept`:** records only entries in scope while keeping every other line in `spec/trace.lock` unchanged and adding no line for unaccepted outside drafts. Only scope errors, `C3` on cards proving a scope requirement, unreadable lines in scope files, and `L7` block. Prints the recorded count, every left-out entry with its kind of change, and the outside error count.
- **Rule `C4`:** scoped `check --only`, `report --only`, and `accept --only` report (and refuse with exit `1`) when an in-scope card proves an out-of-scope requirement whose text is new or changed.
- **Proof states (`planned` vs `due`) and `reqtrace due`:** `spec/trace.lock` (`v2`, backward-compatible with `v1`) records each accepted entry as `planned` (`accept --planned`; missing cards, markers, and `E1`–`E3` are expected open gaps, never errors) or `due` (`L4`, `L6`, `E1`–`E4` are errors). `reqtrace due --only …` moves accepted `planned` entries to `due` when build starts; promoting an unclosed `planned` gap via `accept` without `--allow-gap` is refused.
- **Scoped `check` and `report`:** `check --only` fails only on scope errors, prints the outside error count (and emits `isScoped`/`outsideErrors` in `--json`), and `report --only` prints an `Errors:` section plus per-scope counts (accepted `planned`/`due`, new, changed, unconfirmed, `Met`, errors, open gaps with reasons) alongside filtered sections.
- **Inventory & progress view (`reqtrace status`):** `status [--only <ID-or-AREA|@<file>>]... [--open] [--json]` prints overall and per-area requirement/card status counts (`active`, `proposed`, `retired`, `planned`, `due`, `unaccepted`, `Met ✅/⬜/❌`, marked cards, errors, open gaps) plus grouped open/to-do IDs (`Unaccepted`, `Planned`, `Missing card [L4]`, `Missing marker [L6]`, `Unverified [Met ⬜]`, `Failed [Met ❌]`, `Unconfirmed [C3]`) in text or versioned JSON (`schemaVersion: 1`) without modifying any file.

### Changed

- **Closed-gap cleanup:** `report` lists under `Accepted gaps` only gaps that are still open, and `accept` drops the stored gap reason of any gap that closed.
- **Seamless `v1` lock compatibility:** existing 8-column `v1` lock files from `0.1.0`/`0.2.0` read as `due` without turning pre-existing gaps into errors, and preserve pre-existing open gaps when upgraded to `v2`.

## 0.2.0

### New

- `reqtrace syntax [requirement|card|marker|ignore]` prints the form the tool reads: an example requirement, test card, marker per language, and ignore line that pass the check unchanged, with every allowed field value. It reads and writes no file and runs outside a repository.

### Changed

- Form fixes quote the form. A missing field (F3) names the line to add with its indent, such as `Add the line "  - **Proof:** test"`; a bad value (F4) lists every allowed value. F1–F5 name the `syntax` call. No fix points to `tech-spec.md` any more. `check --json` keeps its fields and `schemaVersion` 1; only the `fix` text changed.

## 0.1.0

### New

- `reqtrace check` reads `spec/requirements/` and `spec/tests/` closed-world: an entry it cannot read is an error, never skipped. It finds one card marker per test in C# (`[Property("Card", "TEST-…")]`), Python (`@pytest.mark.card("TEST-…")`), and Rust (`// card: TEST-…`), and reports broken and missing links and duplicate IDs with file, line, and fix.
- `spec/trace.lock` holds the state a person accepted. A requirement whose text changed after its card was accepted fails until `reqtrace confirm` records that the test still proves it. A gap in an unchanged entry is counted, never failing.
- `--results <file-or-folder>` reads TRX test results; a folder means every `.trx` below it, and the newest result per test wins. A requirement ticked as met fails when its test is missing from the results or did not pass, and a result file older than a marked test file fails as stale.
- `reqtrace show <ID>`, `reqtrace report`, `reqtrace accept [--allow-gap "<reason>"]`, and `--json` (with `schemaVersion` 1).
- About 80 ms per run on Windows and 40 ms on Linux on a repository with 31 requirements. Framework-dependent: one package runs on every platform with the .NET 10 SDK. Verified on Windows x64 and Linux x64; macOS and ARM64 are not verified yet.
