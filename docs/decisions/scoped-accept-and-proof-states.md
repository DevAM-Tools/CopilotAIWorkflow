# Decision — Scoped accept, proof states (`planned` / `due`), and closed-gap cleanup in ReqTrace 0.3.0

**Status:** accepted

**Context:** `reqtrace accept` recorded the entire working tree at once, and every accepted entry immediately demanded test coverage. When two features evolved side by side — or when Feature A's requirements were approved for later while Feature B was built — accepting Feature B accidentally recorded Feature A's unapproved drafts, and parking approved requirements without tests failed `check`. In addition, stored `--allow-gap` reasons stayed in `spec/trace.lock` and `report` even after the gap closed.

**Decision:**
- Add repeatable `--only <ID-or-AREA|@<file>>` across `accept`, `due`, `check`, and `report`. `accept --only` updates only entries in scope, preserves every other lock line unchanged, refuses only on scope errors (plus `C3` on cards proving a scope requirement, scope-file form errors, `L7`, and new rule `C4` for scope cards proving new/changed outside requirements), and lists every left-out entry with its kind of change.
- Add explicit proof states (`planned` and `due`) to `spec/trace.lock` (`# reqtrace lock v2`, 9 columns). `accept --planned` records approved requirements whose build has not started yet (`L4`, `L6`, `E1`–`E3` are expected open gaps, never errors). `reqtrace due --only …` moves accepted `planned` entries to `due` when build starts (`L4`, `L6`, `E1`–`E4` are errors). Keep `reqtrace` workflow-agnostic: packet membership stays in git-ignored ID files passed via `--only @<file>`, while `spec/trace.lock` holds only product facts.
- Read legacy 8-column `v1` lock files seamlessly as `due` and preserve pre-existing open gaps when upgrading to `v2` so existing repositories upgrade to `0.3.0` without surprise failures.
- Show only still-open accepted gaps in `report`, and drop the gap reason of any closed gap on `accept`.

**Rejected:**
- Warning on unscoped `accept` — the tool cannot know what the person approved.
- File lock or git `union` merge driver on `spec/trace.lock` — single-session rule prevents concurrent writes, and `union` keeps duplicate lines per ID.
- Scoping by file path — features share area files.
- Storing packet names inside `spec/requirements/` or `spec/trace.lock` — couples product truth and tool format to ephemeral workflow organization.

**Consequences:** Multiple features can hold approved `planned` requirements in git (`spec/trace.lock`) alongside actively built `due` features while `check` stays deterministic and green. Workflows pass `--only @evolve/<packet>/ids.txt` at every approval and build start.

**Enforced in:** `ScopeFilter` in [`src/ReqTrace/Lock/AcceptScope.cs`](../../src/ReqTrace/Lock/AcceptScope.cs); `TraceLock` in [`src/ReqTrace/Lock/TraceLock.cs`](../../src/ReqTrace/Lock/TraceLock.cs); `TraceApp` in [`src/ReqTrace/Cli/TraceApp.cs`](../../src/ReqTrace/Cli/TraceApp.cs); `LinkChecker` in [`src/ReqTrace/Checking/LinkChecker.cs`](../../src/ReqTrace/Checking/LinkChecker.cs); `EvidenceChecker` in [`src/ReqTrace/Checking/EvidenceChecker.cs`](../../src/ReqTrace/Checking/EvidenceChecker.cs); [`docs/agents.md`](../agents.md); [`tech-reqtrace.md`](../../.github/skills/tech-reqtrace.md).
