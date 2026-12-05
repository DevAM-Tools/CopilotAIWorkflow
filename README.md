# CopilotAIWorkflow

Structured AI agent workflow for **GitHub Copilot**, **Cursor**, **Claude Code** (CLI and VS Code), **OpenAI Codex**
in VS Code, and **Google Antigravity** (VS Code extension, IDE, App, CLI).
The repository also ships NuGet packages for C# style enforcement, invariant string interpolation, exit-point coverage,
and requirement traceability.

[![MIT licensed](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![CSharpStyleChecker](https://img.shields.io/nuget/v/CSharpStyleChecker)](https://www.nuget.org/packages/CSharpStyleChecker/)
[![ExitPointGaps](https://img.shields.io/nuget/v/ExitPointGaps)](https://www.nuget.org/packages/ExitPointGaps/)
[![InvariantStringHelper](https://img.shields.io/nuget/v/InvariantStringHelper)](https://www.nuget.org/packages/InvariantStringHelper/)
[![ReqTrace](https://img.shields.io/nuget/v/ReqTrace)](https://www.nuget.org/packages/ReqTrace/)

**Current packages** — **CSharpStyleChecker** 3.1.0 (built-in `CSC001` line-length formatter via `dotnet format analyzers`) · **ReqTrace** 0.3.0
(scoped `--only`, `planned`/`due` proof states, `reqtrace due`, `reqtrace status`, rule `C4`, closed-gap cleanup) · **ExitPointGaps** 1.1.2 (package cleanup) ·
**InvariantStringHelper** 1.0.0.
Each package releases on its own. See the [CSharpStyleChecker](src/CSharpStyleChecker/CHANGELOG.md),
[ReqTrace](src/ReqTrace/CHANGELOG.md), [ExitPointGaps](src/ExitPointGaps/CHANGELOG.md), and
[InvariantStringHelper](src/InvariantStringHelper/CHANGELOG.md) changelogs and [Migration](#migration-from-deprecated-packages).

---

## Quickstart

Four packages on [nuget.org](https://www.nuget.org/packages?q=Owner%3ADevAM). No extra wiring: add **CSharpStyleChecker** or **InvariantStringHelper** as a `PackageReference`, or register **ExitPointGaps** or **ReqTrace** as a local dotnet tool — `CSharpStyleChecker.CodeFixes` and `ExitPoints` ship inside **CSharpStyleChecker**; no second analyzer or formatter reference.

**Requires:**

| Component | Minimum |
|-----------|---------|
| **CSharpStyleChecker** (analyzer) | [.NET SDK 9.0.300+](https://dotnet.microsoft.com/download) or Visual Studio 2022 17.14+ (Roslyn 4.14; see `Directory.Packages.props`) |
| **InvariantStringHelper** (library) | `net6.0` or later |
| **ExitPointGaps** / **ReqTrace** (CLI) | .NET SDK 10.0 (local tool manifest) |
| **This repository** | .NET SDK 10.0.100 or later, including 11.x (`global.json`, `rollForward: latestMajor`) |

**NuGet vs. repo clone:** Adding `CSharpStyleChecker` via NuGet loads analyzers and the `CSC001` code-fix provider from `analyzers/dotnet/cs` (including bundled `CSharpStyleChecker.CodeFixes.dll` and `ExitPoints.dll`) — no MSBuild targets in the package; analyzers apply only on the project that references the package. Cloning this repo applies the analyzer and code-fix provider automatically via root [`Directory.Build.targets`](Directory.Build.targets) (opt out with `ApplyCSharpStyleChecker=false`).

### 1 — Enforce C# style (analyzer)

From your project directory:

```bash
dotnet add package CSharpStyleChecker
```

Or in `.csproj`:

```xml
<PackageReference Include="CSharpStyleChecker" Version="3.*" />
```

Rebuild. Violations surface as compiler errors (CSC001–CSC009). Format overlong lines automatically with `dotnet format analyzers App.csproj --no-restore --diagnostics CSC001`. No `PrivateAssets`, `IncludeAssets`, or separate `ExitPoints` / formatter package — the NuGet metadata handles that.

[Rule reference](#csharpstylechecker) · [Demo sample](samples/CSharpStyleChecker.Demo/README.md)

### 2 — Exit-point coverage gate (CLI)

**ExitPointGaps** lists exit-point gaps (`exitGaps[]`). Tests + Cobertura + exit-gap JSON in one call. **Gate:** `summary.exitGapCount == 0` (branch gaps informational). Analysis code lives inside the tool — no separate library package.

**Setup** (repo root):

```bash
dotnet new tool-manifest
dotnet tool install ExitPointGaps --version 1.*
dotnet tool restore   # fresh clone / new machine
```

Add MTP to repo-root `global.json` and TUnit to `{Project}.Tests` — see [tech-tunit.md](.github/skills/tech-tunit.md#scope--framework).

| Task | Command |
|------|---------|
| Gate repo (auto-discover solution) | `dotnet tool run exitpointgaps --repo-root .` |
| Gate named solution | `dotnet tool run exitpointgaps run solution path/File.slnx --repo-root . --configuration Release --format agent` |
| Gate project | `dotnet tool run exitpointgaps run project path/Proj.csproj --repo-root .` |
| Plan exits (no test run) | `dotnet tool run exitpointgaps plan project path/Proj.csproj -o exits.json --repo-root .` |

Fix every item in `exitGaps[]`; re-run until `exitGapCount == 0`. Exit codes: `0` pass · `1` gap/failure · `2` usage.

**This repo (contributors):** `dotnet run --project src/ExitPointGaps -c Release -- run --repo-root .`

CLI options: [ExitPointGaps](#exitpointgaps).

---

## NuGet packages

| Package | Version & Downloads | Usage | Role |
|---------|---------------------|-------|------|
| [CSharpStyleChecker](https://www.nuget.org/packages/CSharpStyleChecker/) | [![Version](https://img.shields.io/nuget/v/CSharpStyleChecker)](https://www.nuget.org/packages/CSharpStyleChecker/) [![Downloads](https://img.shields.io/nuget/dt/CSharpStyleChecker)](https://www.nuget.org/packages/CSharpStyleChecker/) | `PackageReference` (`netstandard2.0`+) | Roslyn style analyzer (CSC001–CSC009) and `CSC001` formatter; bundles `CSharpStyleChecker.CodeFixes` and `ExitPoints` |
| [InvariantStringHelper](https://www.nuget.org/packages/InvariantStringHelper/) | [![Version](https://img.shields.io/nuget/v/InvariantStringHelper)](https://www.nuget.org/packages/InvariantStringHelper/) [![Downloads](https://img.shields.io/nuget/dt/InvariantStringHelper)](https://www.nuget.org/packages/InvariantStringHelper/) | `PackageReference` (`net6.0`+) | `Invariant($"…")`: invariant-culture interpolation that allocates only the result |
| [ExitPointGaps](https://www.nuget.org/packages/ExitPointGaps/) | [![Version](https://img.shields.io/nuget/v/ExitPointGaps)](https://www.nuget.org/packages/ExitPointGaps/) [![Downloads](https://img.shields.io/nuget/dt/ExitPointGaps)](https://www.nuget.org/packages/ExitPointGaps/) | Local `dotnet tool install` | `dotnet tool run exitpointgaps` — lists exit-point gaps |
| [ReqTrace](https://www.nuget.org/packages/ReqTrace/) | [![Version](https://img.shields.io/nuget/v/ReqTrace)](https://www.nuget.org/packages/ReqTrace/) [![Downloads](https://img.shields.io/nuget/dt/ReqTrace)](https://www.nuget.org/packages/ReqTrace/) | Local `dotnet tool install` (any project language) | `dotnet tool run reqtrace check` / `status` — checks requirement-to-test trace and open work ([setup](.github/skills/tech-reqtrace.md), [reference](docs/agents.md)) |

`CSharpStyleChecker.CodeFixes` and `ExitPoints` are not published separately; both are included in **CSharpStyleChecker**.

### Migration from deprecated packages

| Deprecated | Replacement | Notes |
|------------|-------------|-------|
| `CSharpStyleValidator` | `CSharpStyleChecker` | Rule IDs **CSV001–CSV008** → **CSC001–CSC008**; editorconfig `csc_max_line_length` |
| `CoverageGap.Tool` | `ExitPointGaps` | CLI: `dotnet tool run exitpointgaps` (was `coveragegap`) |
| `CoverageGapAnalysis` | `ExitPointGaps` | Analysis merged into the tool assembly — no `PackageReference` |

Each package releases on its own version line, packs alone (`dotnet pack src/{Project}/{Project}.csproj -c Release` → `artifacts/release/`, after emptying the `bin/` output; [guide](docs/guides/release-a-package.md)), and ships its own `PACKAGE_README.md`. The lines restarted at **1.0.0** with the rename; CSharpStyleChecker **2.0.0** continues that new line, not the old `CSharpStyleValidator` 2.x. Package histories: [CSharpStyleChecker](src/CSharpStyleChecker/CHANGELOG.md), [ReqTrace](src/ReqTrace/CHANGELOG.md), [ExitPointGaps](src/ExitPointGaps/CHANGELOG.md), [InvariantStringHelper](src/InvariantStringHelper/CHANGELOG.md). Repo / workflow: [CHANGELOG.md](CHANGELOG.md).

---

## Why this repository exists

Default chat behavior is fast but inconsistent across sessions. This setup enforces deterministic, auditable agent behavior.

- Requirements-driven development: `/evolve` takes what the software must do and specifies, plans, builds, tests, verifies, and documents it across multiple feature packets. A person acts only at speaking gates (**Spec Gate**, **Decision Gate**, **Release Gate**, **Commit Stop**), receiving plain-language, slice-grouped packets ([decision record](docs/decisions/evolve-packets-and-gates.md)).
- Agents decide details themselves and ask only about decisions that change a requirement, public API, format, security posture, limit, dependency, or architecture boundary; other work continues meanwhile (`copilot-instructions.md` Section 4.16).
- Requirements and test content live in a tracked `spec/` with stable IDs. `reqtrace` verifies the trace and reports open work (`reqtrace status`), while `/evolve` Stage 5 and `/review` keep domain pages and docs aligned.
- Used alone, `/implement` still requires an approved plan.
- Explicit phases: evolve, requirements, plan, implement, review, council, commit-message, illustrate, docs-repair, port-dotnet-rust, port-dotnet-rust-loop.
- Docs move with code: a small doc set (README, architecture with a one-screen Overview, concepts, domain, decision records); agents read in tiers before acting, so context stays small; the architecture is a contract; learned knowledge lands in its home in the same run; contract doc comments on every item with Related links by meaning or dependency (never usages); an Impact search before edits and a Sync check before anything is done ([`tech-docs.md`](.github/skills/tech-docs.md)).
- Every editing run ends with the same run report, also when it stops early: what is **not done** comes first, then decisions, problems, and deviations. Questions carry context and always allow a free-text answer ([`tech-reporting.md`](.github/skills/tech-reporting.md)).
- APIs cannot be used wrongly by accident and do not drift apart: misuse-prone shapes and state-dependent members are removed or justified, a new parallel path for an existing task is weighed in planning, and reviews find misuse-prone, redundant, or inconsistent APIs in existing code too (`copilot-instructions.md` Section 4.12).
- Review loops until zero Error findings (or explicit block).
- Warnings treated as defects.
- Plans lock the implementation (Before/After) so a weaker agent can execute them; reviews lock the fix the same way (`How` + Problem/Fix). Prefer snippets over prose in those artifacts; extra illustration code is welcome. Chat may use natural prose.

---

## Repository structure

| Path | Role |
|------|------|
| [`.github/copilot-instructions.md`](.github/copilot-instructions.md) | **SSOT** — always-on policy, quality contract, tech-load protocol, communication |
| `custom_instructions.md` | Optional overlay at repo root — extra instructions to follow when the file exists |
| [`.github/skills/workflow-*.md`](.github/skills/) | **SSOT** — workflow stages (loaded on `/plan`, `/implement`, `/requirements`, …) |
| [`.github/skills/tech-*.md`](.github/skills/) | **SSOT** — technology rules (loaded on scope trigger) |
| [`.cursor/rules/copilot-ai-workflow.mdc`](.cursor/rules/copilot-ai-workflow.mdc) | Cursor always-on bootstrap (pointers only) |
| [`.cursor/commands/`](.cursor/commands/) | Cursor slash commands (`/evolve`, `/requirements`, `/plan`, `/implement`, `/review`, `/council`, `/commit-message`, `/illustrate`, `/docs-repair`, `/port-dotnet-rust`, `/port-dotnet-rust-loop`) |
| [`.claude/skills/`](.claude/skills/) | Per-skill Agent Skill pointers for Claude Code, Cursor, GitHub Copilot in VS Code, and Google Antigravity |
| [`.agents/skills/`](.agents/skills/) | Shared workflow and technology skill entry for Codex |
| [`.agents/skills.json`](.agents/skills.json) | Google Antigravity skill manifest: adds `.claude/skills/` |
| [`.agents/rules/copilot-ai-workflow.md`](.agents/rules/copilot-ai-workflow.md) | Google Antigravity always-on bootstrap (pointers only; tool mapping) |
| [`CLAUDE.md`](CLAUDE.md) | Claude Code bootstrap (imports the SSOT instructions; tool mapping) |
| [`AGENTS.md`](AGENTS.md) | Codex and Google Antigravity bootstrap; cross-tool SSOT map |
| [`docs/architecture.md`](docs/architecture.md) | Components of this repository, where they are, and what is easy to miss when changing them |

---

## SSOT layering

Each concern has exactly one authoritative file under `.github/`. The [tool entry points](docs/architecture.md#tool-pointers)
reference those files by path.

| Concern | SSOT |
|---------|------|
| Quality, tech triggers, artifact fidelity | `.github/copilot-instructions.md` |
| Optional repo overlay | `custom_instructions.md` (root; skip if missing) |
| Workflow stages and gates | `.github/skills/workflow-*.md` |
| Build, CPM, dependencies | `.github/skills/tech-solution.md` |
| C# / Rust / Python / tests / Blazor / SourceGen | respective `.github/skills/tech-*.md` |
| Copilot user entry | `.github/copilot-instructions.md`, `.claude/skills/` |
| Cursor user entry | `.cursor/commands/` |
| Claude Code user entry | `CLAUDE.md`, `/workflow-*` skills |
| Codex user entry | [`AGENTS.md`](AGENTS.md), [`$repo-workflow`](.agents/skills/repo-workflow/SKILL.md) |
| Google Antigravity user entry | [`.agents/rules/copilot-ai-workflow.md`](.agents/rules/copilot-ai-workflow.md), `/workflow-*` skills |

Entry points read `copilot-instructions.md`, `custom_instructions.md` when present, plus one workflow skill. No partial checklists.

---

## Configuration precedence

1. [`.github/copilot-instructions.md`](.github/copilot-instructions.md)
2. `custom_instructions.md` when present (overlay; cannot weaken Section 4)
3. Skills loaded per Tech Load Protocol (Section 3) and workflow triggers (Section 6)

Cursor: [`.cursor/rules/copilot-ai-workflow.mdc`](.cursor/rules/copilot-ai-workflow.mdc) is a bootstrap only — it does not override SSOT content.
The same holds for the Google Antigravity rule [`.agents/rules/copilot-ai-workflow.md`](.agents/rules/copilot-ai-workflow.md).

---

## On-Demand skills

| Skill | Load when |
|-------|-----------|
| `tech-csharp.md` | `*.cs` in scope — style, types, errors and logging, security, async, thread safety, allocation and performance |
| `tech-rust.md` | `*.rs` / `Cargo.toml` / `Cargo.lock` in scope |
| `tech-pyo3.md` | PyO3 (`pyo3`/`maturin` in `Cargo.toml`/`pyproject.toml`, `pyo3::*`, or planning Rust→Python bindings) — crate split, `Bound` API, `py.detach` / free-threading, Pythonic API, typed exceptions, GC cycles, `.pyi` stubs, `maturin` packaging |
| `tech-rust-c-abi.md` | Rust stable C ABI (`cdylib`/`staticlib` C exports, `extern "C"`, `cbindgen`, or planning a stable C ABI) — opaque handles, `catch_unwind`, allocator symmetry, input validation, callbacks, ABI versioning, C/C++ test harness |
| `tech-rust-plugins.md` | Rust dynamic plugin systems (`libloading`, `abi_stable`, `stabby`, or planning runtime plugins) — boundary Decision Gate (native vs WASM vs IPC vs hybrid), C-vtable+SDK vs `abi_stable` vs `stabby`, capability negotiation, `Library` drop order, fault isolation, host bridge, fixture `cdylib` tests |
| `tech-rust-wasm-plugins.md` | Rust WebAssembly plugins (`wasmtime`, `wit-bindgen`, `*.wit`, `wasm32-wasip2`, or planning sandboxed WASM plugins) — Component Model / WIT, fuel/epoch & `StoreLimits` sandboxing, deny-by-default WASI, `.cwasm` safety, `InstancePre`, fixture `.wasm` tests |
| `tech-python.md` | `*.py` / `pyproject.toml` / `*.pyi` in scope — strict typing |
| `tech-csharp-profiling.md`, `tech-rust-profiling.md`, `tech-python-profiling.md` | Only when a measurement is needed — profiling without admin rights |
| `tech-test.md` | Tests or production APIs in scope — case design; host safety (no window, global change, or process flood in a test run) |
| `tech-tunit.md` | `*Tests.cs` / `{Project}.Tests` / `{App}.UiTest`; `global.json`; also C# production review |
| `tech-pytest.md` | pytest files in scope |
| `tech-rust-test.md` | Rust unit/integration tests |
| `tech-web.md` | Product web UI (plan time, even before HTML files) — responsive layout, locked breakpoints per device class, width policy, compact density scale and target sizes per pointer class, state lists as entries, tables that become designed cards, overflow, icon actions and tooltips, muted dark-theme color tokens, CSS/JS placement, a11y |
| `tech-playwright.md` | Web UI (plan time, even before spec files) — test and debug; create-time illustration verify |
| `tech-blazor.md` | `.razor` / `.razor.cs` / `.razor.css` — Blazor mechanism on top of `tech-web.md` |
| `tech-flet.md` | Flet (`flet` in `pyproject.toml` or `import flet`, including at plan time) — Flet 1.x Python UI (`ft.run`, declarative components, single-threaded async loop, session isolation, dark theme, virtualization, security, testing) |
| `tech-sourcegen.md` | Generator code in scope |
| `tech-solution.md` | Build files, `.csproj`, `.editorconfig`, `GlobalUsings.cs`, packing or releasing a package, NuGet restore failures from vulnerable packages |
| `tech-dotnet-rust.md` | .NET → Rust port, `port/**` — Idiom Map, ownership, `Text`, optimizations |
| `tech-docs.md` | Code, comments, or docs in scope (every plan, implement, review) — doc set with README and architecture required, reading tiers, architecture as contract, required architecture diagrams, no ASCII diagrams, doc-comment contract, Related and `Sync:` references, comment tags, large-file sections, Impact search, Sync check |
| `tech-docs-templates.md` | Creating or restructuring a project doc; `/docs-repair` — README, architecture with its required component and flow diagrams, concepts, domain, decision record, guide; before drawing a diagram — SVG by default, Mermaid only for a small straight chain, when a plan or review earns a picture, SVG form, animation |
| `tech-spec.md` | Requirements, plan, implement, review, evolve; `spec/**`, `docs/domain/**` — living spec format, stable IDs, trace, integrity checks, domain knowledge |
| `tech-reqtrace.md` | Requirements, plan, implement, review, evolve; `spec/trace.lock`, `.config/dotnet-tools.json` — setting up and calling `reqtrace` (`--only`, `planned`/`due` proof states, `due`, `status`, rule `C4`, parallel work, and lock-conflict recovery) |
| `tech-reporting.md` | Before a blocker, decision card, Spec delta, briefing, progress note, or run report — outsider-perspective forms, slice-grouped deltas, consequences, and length budgets |
| `tech-agent-access.md` | An application's UI features, CLI, REST, MCP, or library API — how agents use the product |
| `tech-sweep.md` | `/plan`, `/review`, `/council` — the five named views |
| `tech-limits.md` | A trust-boundary limit in scope (plan, review) — principles, mechanism, project decisions, audit and register, reference implementations |
| `tech-instructions.md` | Instructions, skills, or pointer files in scope — authoring rules, the four doc mechanisms of a new language skill, compaction without loss, workflow-kit change coupling |
| `workflow-docs-repair.md` | `/docs-repair`; realign docs with code in an existing project; decision cards; resumable ledger |
| `workflow-port-dotnet-rust.md`, `workflow-port-dotnet-rust-books.md` | `/port-dotnet-rust`; intake, alignment into `port/MANIFEST.md`, closing audit; books templates |
| `workflow-port-dotnet-rust-loop.md` | `/port-dotnet-rust-loop`; autonomous unit loop with balanced books |
| `workflow-evolve.md`, `workflow-evolve-templates.md` | `/evolve`, `/evolve <packet>`, `/evolve status`; multi-feature packets, Spec/Decision/Release Gates, Commit Stop, safety stops, cross-repo deps; templates load on state/status/stop writing |
| `workflow-requirements.md` | `/requirements`; atomic `REQ-<AREA>-<TOPIC>` entries in `spec/`; also before `/plan` when none exist |
| `workflow-plan.md`, `workflow-plan-templates.md` | `/plan`; the templates load at the writing stage |
| `workflow-implement.md` | `/implement`; docs per step; briefing; Closing Review |
| `workflow-review.md`, `workflow-review-templates.md` | `/review`; file mode default; `chat only` opt-in; public-release verdict; the templates load at the output stage |
| `workflow-council.md` | `/council`; Lite/Full decision council, Spec gap check, and Exam on request (Sweep lives in `tech-sweep.md`) |
| `workflow-commit-message.md` | `/commit-message`; complete message; git after the file is out of scope |
| `workflow-illustrate.md` | `/illustrate`; didactic HTML zip or SVG-only file; ask before vendoring libraries into `vendor/` |

Agents must read matching skills before edits. Missing skill when trigger matches = Error in review.

Always-on policy: [`.github/copilot-instructions.md`](.github/copilot-instructions.md)
(terms in §5.1). Skills load only on trigger. Do not record instruction line
counts here.

`spec/` and `docs/domain/` are tracked. `plans/`, `reviews/`, `councils/`, `illustrations/`, `docs-repair/`, and `evolve/` are git-ignored workflow history and ephemeral `/evolve` state ([decision record](docs/decisions/public-repo-hygiene.md)). Existing files there are historical unless the user names one. Follow the matching workflow-skill templates, not those artifacts.

---

## Workflow overview

Stages live in workflow skills only. Pointer files do not repeat them.

### `/evolve` at a glance

![Evolve workflow packet states and speaking human stops](docs/images/evolve-flow.svg)
Mirrors: [`.github/skills/workflow-evolve.md`](.github/skills/workflow-evolve.md) · Full user guide: [docs/guides/evolve-workflow.md](docs/guides/evolve-workflow.md).

- **Evolve:** `workflow-evolve.md` — manages multiple feature packets in one repository via a **Packet table** in `evolve/state.md`, per-packet `evolve/<packet>/` folders (deleted after all slices are `committed`), persistent `evolve/handoffs/`, and read-only `/evolve status` on one screen. Dictated input → plain-language, slice-grouped Spec delta → **Spec Gate** (records requirements as `planned`, or splits packets above ~15 requirements) → one slice at a time (per-slice `planned → due`, plan, tests first, implement with per-step `Step check` and ≤ 2 Closing Review iterations, prove as a user, capture any discovered emergent behavior as proposed requirements) → Close slice (domain inbox + history hygiene) → **Release Gate** (briefing + `include`/`omit` discovered items; blocks on provisional decisions) → **Commit Stop** (clean-state checks, `evolve/<packet>/commit_message.md` + `commit_paths.txt`, waits for `committed [<packet>]`). Open questions wait at **Decision Gate**; mid-build or parallel-session dictation drops verbatim into `evolve/inbox/<slug>.md`; `Session:` guards against concurrent sessions; `Depends on` supports read-only `<repo-path>#<packet>` cross-repo dependencies and inbox-format handoffs ([guide](docs/guides/evolve-workflow.md), [decision record](docs/decisions/evolve-packets-and-gates.md)). Where the tool supports subagents, a cheaper Builder writes step tests/code and the Lead verifies each handoff ([decision record](docs/decisions/evolve-builder.md))
- **Requirements:** `workflow-requirements.md` — atomic, contradiction-free requirements (`REQ-<AREA>-<TOPIC>`) kept in `spec/`, checked against the existing spec; Full or Delta mode; context prose has no IDs; skip reinventing when the user already supplied them; a Spec council hunts gaps before you approve ([decision record](docs/decisions/spec-council.md))
- **Plan:** `workflow-plan.md` — Interactive, or Autonomous inside `/evolve`; attached docs, sweep, Grill Me on Decision-class points only, locked `How` + Before/After, schematic API and interface snippets immediately before the steps, links to requirements and `TEST-<AREA>-<TOPIC>` cards, step Experience/Acceptance, an **Expected Experience** section right after Step Overview, an Impact search and a required `Docs` field per step, then a requirements walk **and** a conversation walk, Requirements-fit
- **Implement:** `workflow-implement.md` — read the plan in full, execute steps
  and `TEST-<AREA>-<TOPIC>` content, update the step’s docs and run the Sync
  check, verify requirements at step close (tick `Met` in the linked
  requirements file), a step check on the step's diff and what it touches, tick accepted finding
  Status in the review Summary together with the finding Status line,
  a three-line **progress note** (`▶`) in chat after each step (position and
  what is left, done, next, waiting on you), a **briefing** ranked by where attention pays off (concept, type roles, data
  flow, a card per Judge and Sample file), one full-scope
  **Closing Review** (Exam only on request), and a **run report** in chat on
  every exit (not done, needs you, problems, deviations)
- **Review:** `workflow-review.md` — skeptical auditor (Skeptic + Outsider);
  public-release verdict for the **scope**; Summary Findings table has a
  Status column (`⬜` at write time; `/implement` ticks it) and links each
  finding ID to its block, plus a
  hunt-results table (Docs code and Docs project are separate hunts); ignore prior `reviews/review_*.md`
  unless named; Section 3 skill load; locked finding `How` with Problem/Fix
  before/after code (extra illustration snippets welcome); Section 4.6 links;
  **default** runs tests and writes `reviews/review_<slug>_<n>.md`; static on
  explicit reduced scope; `chat only` / `ohne Review-Datei` opt-in
- **Council:** `workflow-council.md` — five views by **one agent** (the session; a Full, Spec, or Exam council in its Full form may run in one fresh-context subagent where the tool allows; a Lite council, a Lite Exam included, stays in the session); Sweep in `/plan`; Lite/Full on `/council`; Exam on request after the Closing Review; Spec on every draft Spec delta, which hunts gaps (errors, limits, lifecycle, concurrency, testability, architecture) before you approve
- **Docs-repair:** `workflow-docs-repair.md` — existing projects: inventory docs and code units, audit each unit’s claims against code and tests, fix doc-side drift when evidence decides, ask with self-contained `DRIFT-<AREA>-<TOPIC>` decision cards when it does not, hand code-side fixes to `/implement` as findings, backfill doc comments with Related links, the architecture Overview and component sections, concepts, and the domain doc; resumable ledger in `docs-repair/<slug>.md` (git-ignored; durable answers move to `docs/`)
- **Commit-message:** `workflow-commit-message.md` — named scope, complete specific message (names, before/after, examples) in `commit_message.md`; `CHANGELOG.md` when the scope is a release; git after the file is out of scope
- **Illustrate:** `workflow-illustrate.md` — teaching design and storyboard first; every motion shows a real state change of the subject; teaching checks at create time; HTML zip, no build; asks before
  vendoring allowlisted libraries (download into `vendor/`, relative paths,
  offline); Playwright verifies at create time only
- **Port-dotnet-rust:** `workflow-port-dotnet-rust.md` — complete, content-equivalent .NET → Rust port: Phase 0 intake and machine inventory, Phase 1 human alignment into `port/MANIFEST.md`, Phase 2 autonomous loop, Phase 3 closing audit, with every public member, behavior item, and .NET test booked
- **Port-dotnet-rust-loop:** `workflow-port-dotnet-rust-loop.md` — autonomous .NET → Rust unit loop on an approved `port/MANIFEST.md`: one unit per iteration (tests first, implement, verify, equivalence hunt), balanced books in `port/`, blockers booked instead of asked, state in `port/STATUS.md`

Review gates and status updates: `workflow-implement.md` Stage 2 and the plan's Step Overview.

---

## Cursor usage

Cursor picks up the workflow automatically when this repo (or a copy) is open:

| Mechanism | How to use |
|-----------|------------|
| Always-on rule | `.cursor/rules/copilot-ai-workflow.mdc` loads on every session |
| Slash commands | Type `/evolve`, `/requirements`, `/plan`, `/implement`, `/review`, `/council`, `/commit-message`, `/illustrate`, `/docs-repair`, `/port-dotnet-rust`, or `/port-dotnet-rust-loop` in chat |
| Agent skills | Cursor loads `.claude/skills/` for compatibility; each points to `.github/skills/` SSOT. Do not add `.cursor/skills/` — Cursor would list every skill twice |
| `AGENTS.md` | Overview and SSOT map for any agent reading project instructions |

Natural-language triggers (`plan this feature`, `capture requirements`, `review the PR`, `council this`, `commit message for staged`, `illustrate this API`, `repair the docs`) work the same as slash commands per `copilot-instructions.md` Sections 1 and 6.

---

## Claude Code usage (CLI and VS Code extension)

| Mechanism | How to use |
|-----------|------------|
| Bootstrap | `CLAUDE.md` imports `.github/copilot-instructions.md` on every session |
| Workflows | Type `/workflow-plan`, `/workflow-implement`, `/workflow-review`, … followed by the argument. `/plan` and `/review` are built-in Claude Code commands, not these workflows |
| Skill list | `/skills`, or type `/` for the menu |
| Attach files (VS Code extension) | Hold `Shift` while dragging files into the prompt box, type `@` plus a file name, or press `Alt+K` to insert the current selection |

---

## GitHub Copilot usage

GitHub Copilot in VS Code loads [`.github/copilot-instructions.md`](.github/copilot-instructions.md) automatically and discovers the standardized Agent Skills in [`.claude/skills/`](.claude/skills/) (`/workflow-evolve`, `/workflow-plan`, `/workflow-review`, … or natural-language triggers). Legacy `.github/prompts/*.prompt.md` files were removed to avoid VS Code's prompt-migration banner and duplicate triggers.

---

## Codex usage (VS Code extension)

Open the repository root in VS Code and start a new chat in the OpenAI Codex extension. Codex reads
[`AGENTS.md`](AGENTS.md) and follows its link to the central instructions.

Type `$`, select `repo-workflow`, and add the request after the skill mention. For example,
`$repo-workflow /review chat only for the current diff` selects the repository's review workflow.
`$repo-workflow Load tech-csharp and explain the naming rule` selects the C# technology skill.
You can also request a workflow in ordinary language, such as “Use the repository review workflow to review the current diff.”
The [central workflow table](.github/copilot-instructions.md#6-workflow-entry) lists the available triggers.
See [OpenAI's skill discovery and invocation guide](https://learn.chatgpt.com/docs/build-skills#how-chatgpt-and-codex-use-skills).

---

## Google Antigravity usage (VS Code extension)

Install the [Antigravity for Visual Studio Code](https://marketplace.visualstudio.com/items?itemName=Google.google-antigravity)
extension (VS Code 1.90 or later), open the repository root, and start an agent chat. The same files work in the
Antigravity IDE, App, and CLI.

| Mechanism | How to use |
|-----------|------------|
| Always-on rules | Antigravity loads [`AGENTS.md`](AGENTS.md) and [`.agents/rules/copilot-ai-workflow.md`](.agents/rules/copilot-ai-workflow.md) on every turn; both point to `.github/copilot-instructions.md` |
| Skills | [`.agents/skills.json`](.agents/skills.json) adds every pointer in `.claude/skills/`; the agent picks a skill by its description |
| Workflows | Type `/workflow-plan`, `/workflow-implement`, `/workflow-review`, … followed by the argument, or ask in plain language (`plan this feature`) |
| Integrated browser | `/browser` drives local Chrome through Chrome DevTools MCP ([`tech-playwright.md` § Integrated browser & IDE debug](.github/skills/tech-playwright.md#integrated-browser--ide-debug)) |

Do not convert the workflows into legacy Antigravity workflows (`.agents/workflows/`). Antigravity deprecated them in
favor of skills. See [Rules](https://antigravity.google/docs/rules/), [Skills](https://antigravity.google/docs/skills/),
and [Customization discovery](https://antigravity.google/docs/customization-discovery/).

---

## Adopting the agent workflow in another repository

Copy [`.github/copilot-instructions.md`](.github/copilot-instructions.md) and [`.github/skills/`](.github/skills/) into the
same paths in the destination repository. Then add the entry points for the tools you use.

| Tool | Entry points |
|------|--------------|
| Codex | Copy the [`repo-workflow` skill folder](.agents/skills/repo-workflow/) into `.agents/skills/`. Add the opening instructions from [`AGENTS.md`](AGENTS.md) to the destination's root `AGENTS.md`. |
| GitHub Copilot | Copy [`.claude/skills/`](.claude/skills/) for standardized Agent Skill discovery (GitHub Copilot loads `.github/copilot-instructions.md` and `.claude/skills/` natively without `.github/prompts/`). |
| Cursor | Copy [`.cursor/`](.cursor/) and [`.claude/skills/`](.claude/skills/). |
| Claude Code | Copy [`.claude/skills/`](.claude/skills/) and merge the [`CLAUDE.md`](CLAUDE.md) bootstrap into the destination's root `CLAUDE.md`. |
| Google Antigravity | Copy [`.claude/skills/`](.claude/skills/), [`.agents/skills.json`](.agents/skills.json), and [`.agents/rules/`](.agents/rules/). `.agents/rules/copilot-ai-workflow.md` bootstraps on its own without `AGENTS.md`. Merge an existing `.agents/skills.json` by adding the `.claude/skills` entry. |

Keep the same entry-point paths when copying the kit so every reference to `.github/` resolves in the destination
repository.

Keep the destination's project instructions, documentation, copyright, and license files. Put additional project rules
in the optional root `custom_instructions.md`.

### Update and adoption steps

1. **Copy kit files per tool** using the table above, preserving the `.github/` paths. List any files present in the destination repository under `.github/skills/`, `.claude/skills/`, `.cursor/`, or `.agents/` that are absent from the kit — **never delete them automatically** (remove legacy `.github/prompts/` files only if you want to retire VS Code's prompt-migration prompt).
2. **Move legacy workflow state:** if `spec/state.md` or `spec/open.md` exist in the destination repository, move their content into `evolve/` (`evolve/state.md`, `evolve/open.md`) and remove the legacy files from git.
3. **Add `.gitignore` rules:** add the canonical ignore rules from [`.github/skills/tech-docs-templates.md` § `.gitignore`](.github/skills/tech-docs-templates.md#gitignore) so ephemeral workflow artifacts (`plans/`, `reviews/`, `councils/`, `illustrations/`, `docs-repair/`, `evolve/`, `commit_message.md`) stay local, and uncomment the optional block for a public clean-room repo that keeps AI/ReqTrace tooling local ([decision record](docs/decisions/public-repo-hygiene.md)).
4. **Set ReqTrace to `0.3.0`:** run `dotnet tool install ReqTrace --version 0.3.0` (or `dotnet tool update ReqTrace --version 0.3.0` if already listed in `.config/dotnet-tools.json`).
5. **Record the first baseline per area:** run `dotnet tool run reqtrace accept --planned` to record committed specs as planned, then run `dotnet tool run reqtrace due --only <AREA>` for each area that is already built or under active build.
6. **Verify:** open the destination repository root in the intended tool and confirm its entry point reaches `.github/copilot-instructions.md`.

---

## Solution components

| Project | Role |
|---------|------|
| [`CSharpStyleChecker`](src/CSharpStyleChecker/) | Roslyn analyzer NuGet (CSC001–CSC009) |
| [`CSharpStyleChecker.CodeFixes`](src/CSharpStyleChecker.CodeFixes/) | Roslyn `CSC001` `CodeFixProvider` and multi-pass `FixAllProvider` (bundled in analyzer package) |
| [`ExitPoints`](src/ExitPoints/) | Roslyn exit-point collection (bundled in analyzer package) |
| [`InvariantStringHelper`](src/InvariantStringHelper/) | NuGet library: `Invariant($"…")` for .NET 6+ |
| [`ExitPointGaps`](src/ExitPointGaps/) | CLI + analysis — `dotnet tool run exitpointgaps` (`run` / `plan`; lists exit-point gaps) |
| [`ReqTrace`](src/ReqTrace/) | CLI — checks the links between requirements, test cards, and tests ([usage](docs/agents.md)); dotnet tool `reqtrace` |
| [`samples/CSharpStyleChecker.Demo`](samples/CSharpStyleChecker.Demo/) | `netstandard2.0` analyzer demo (CSC*), source generator, packed NuGet verification |

---

## CSharpStyleChecker

Roslyn analyzer enforcing CopilotAIWorkflow C# style as **compiler errors**. The analyzer assembly targets `netstandard2.0` and applies to SDK-style consumers from `netstandard2.0` through current .NET (including source generators). Requires a host SDK with Roslyn 4.14+ (see Requirements above).

| ID | Rule |
|----|------|
| CSC001 | Max 120 visible characters. Count comments and interpolation holes. Mask string and character contents. |
| CSC002 | No `var` |
| CSC003 | Private members use `_PascalCase` with [documented exemptions](.github/skills/tech-csharp.md#naming) |
| CSC004 | No `.Result` / `.Wait()` / `GetAwaiter().GetResult()` on `Task` / `Task<T>` / `ValueTask` / `ValueTask<T>`; no `Task.WaitAll` / `Task.WaitAny` |
| CSC005 | `using` only in `GlobalUsings.cs` |
| CSC006 | At most one exit point per source line per callable; `?:`, switch, `??`, `??=` allowed when arms are on separate lines. Covers methods, constructors, destructors, operators, conversions, accessors, expression-bodied properties and indexers, and local functions. Does not cover lambdas or anonymous methods. |
| CSC007 | `volatile` fields: plain read/write allowed; `++`/`--`/`+=` require `Interlocked` |
| CSC008 | Target-typed `new()` and `[]` (exempt: interface/base targets, polymorphic construction, ctor args, throw, non-collection-expression targets such as `ReadOnlyMemory<T>`) |
| CSC009 | Interpolated strings must use `Invariant($"…")` from the InvariantStringHelper package, `string.Create`, or `StringBuilder.Append` with `CultureInfo.InvariantCulture`; `FormattableString.Invariant` is an error where `string.Create` binds (.NET 6+) and allowed on `netstandard2.0`; culture-sensitive `ToString` must pass `CultureInfo.InvariantCulture` |

XML documentation on public APIs is enforced by built-in **CS1591** when `GenerateDocumentationFile` and `TreatWarningsAsErrors` are enabled.

**Optional configuration and automatic formatting**

| Setting / command | Purpose |
|-------------------|---------|
| `build_property.csc_max_line_length = N` in `.editorconfig` | Override CSC001 line length (package default 120) |
| `dotnet format analyzers App.csproj --no-restore --diagnostics CSC001` | Wrap overlong C# code constructs and standalone `//` / `///` prose comments to the configured width (`3.1.0`+) |

Full setup and verification workflow: [`tech-csharp.md` § Line length and formatting](.github/skills/tech-csharp.md#line-length-and-formatting).

**Build from source**

```bash
dotnet build CopilotAIWorkflow.slnx -c Release
```

A build writes no package. `dotnet pack src/{Project}/{Project}.csproj -c Release` writes `artifacts/release/{Project}.{version}.nupkg` for `CSharpStyleChecker`, `InvariantStringHelper`, `ExitPointGaps`, and `ReqTrace` ([guide](docs/guides/release-a-package.md)).

---

## InvariantStringHelper

```xml
<PackageReference Include="InvariantStringHelper" Version="1.*" />
```

```csharp
global using static InvariantStringHelper.InvariantText;

string message = Invariant(
    $"Rejection rate: {rate:P1}, "
    + $"count={count}");
```

Formats under the invariant culture and allocates only the result string. Requires `net6.0` or later; `netstandard2.0` projects keep `FormattableString.Invariant`. Together with **CSharpStyleChecker** use 1.2.0 or later: 1.1.0 reports the call as CSC009. Why this form and not the alternatives: [decision record](docs/decisions/invariant-interpolation.md). Package history: [InvariantStringHelper CHANGELOG](src/InvariantStringHelper/CHANGELOG.md).

---

## ExitPointGaps

CLI options (commands and workflow: [§2](#2--exit-point-coverage-gate-cli) · [tech-tunit.md](.github/skills/tech-tunit.md)).

| Option | Purpose |
|--------|---------|
| `--repo-root <path>` | Repository root (default: current directory) |
| `--configuration <cfg>` | Build/test configuration (default: `Release`) |
| `--format agent\|compact\|text` | Report shape (`plan` supports `agent` / `text`) |
| `-o <path>` | Output file or directory (relative paths under `--work-dir`) |
| `--work-dir <path>` | Isolated run directory (default: unique temp folder per invocation) |
| `--test-project <path>` | Override paired test project (single `project` target only) |
| `--cobertura <file>` | Skip test run; use existing Cobertura (`run` only) |
| `--include-snippet` | Add source snippets to gap entries |
| `--no-build` | Skip `dotnet build` before test/compile |
| `--skip-no-tests` | On `run` only: skip production projects without a paired test project |
| `--no-fail` | Exit `0` even when the gate fails |
| `--keep-work-dir` | Retain work directory after completion |
| `--max-parallelism <n>` | Cap per-project parallelism (default: all projects in scope) |
| `--stream` | Emit NDJSON project lines to stdout (multi-project) |
| `--no-stream` | Disable default stdout streaming |

### Performance

Multi-project runs are parallel by default (all projects in scope concurrently). On this repository (`CopilotAIWorkflow.slnx`, Release, `--no-build`): serial ~22.8s vs parallel ~12.0s (~47% faster).

| Technique | Effect |
|-----------|--------|
| Default parallelism | All scoped projects run concurrently |
| `--max-parallelism <n>` | Cap concurrency on memory-constrained machines |
| Solution pre-build + `--no-build` | Skip repeated builds across projects |
| Directory `-o reports/` | `summary.json` (schema v3) + per-project `{Name}.json` |
| `--stream` / `--no-stream` | NDJSON stdout for multi-project runs without `-o` |

Aggregated output uses **schema v3** (`projects[].reportFile` indirection). Load each report file for `exitGaps[]`.

---

## License

Copyright © 2026 DevAM. Licensed under MIT. See [LICENSE](LICENSE).

## Changelog

See [CHANGELOG.md](CHANGELOG.md) (repo / workflow), [CSharpStyleChecker](src/CSharpStyleChecker/CHANGELOG.md), [ReqTrace](src/ReqTrace/CHANGELOG.md), [ExitPointGaps](src/ExitPointGaps/CHANGELOG.md), and [InvariantStringHelper](src/InvariantStringHelper/CHANGELOG.md).
