# Changelog

All notable changes to this project are documented in this file.

## Unreleased

Package release notes (full detail):

| Package | Version | Changelog |
|---------|---------|-----------|
| CSharpStyleChecker | 3.1.0 | [Package changelog](src/CSharpStyleChecker/CHANGELOG.md#310) |
| ExitPointGaps | 1.1.2 | [src/ExitPointGaps/CHANGELOG.md](src/ExitPointGaps/CHANGELOG.md) |
| ReqTrace | 0.3.0 | [src/ReqTrace/CHANGELOG.md](src/ReqTrace/CHANGELOG.md) |
| InvariantStringHelper | 1.0.0 (unchanged) | [src/InvariantStringHelper/CHANGELOG.md](src/InvariantStringHelper/CHANGELOG.md) |

### Workflow kit

- **Rule change** Added a `❗❗` external publishing gate to [`copilot-instructions.md`](.github/copilot-instructions.md) §4.11 (`Git and Publishing`): forbids publishing packages/releases or uploading/transmitting any repository or user data externally across commands, API/HTTP calls, MCP tools, and browser actions without explicit user approval (local build/pack or guide/plan/script steps never imply approval). Updated `tech-instructions.md`, `tech-solution.md`, `.agents/rules/copilot-ai-workflow.md`, and `CLAUDE.md` pointers accordingly.
- **Multi-packet `/evolve`, speaking gates, safety stops, discovered behavior, and cross-repo dependencies** Replaced `Gate A`/`Gate E`/`Gate B` with speaking names (**Spec Gate**, **Decision Gate**, **Release Gate**, **Commit Stop**) across the kit, pointers, and README. Added the multi-feature packet table in `evolve/state.md` (11 closed statuses including `planned` and `on-hold (<prior-status>)`), per-packet `evolve/<packet>/` workspaces (`ids.txt`, `queue.md`, `commit_message.md`, `commit_paths.txt`; deleted after all slices commit), persistent `evolve/handoffs/`, read-only `/evolve status`, kept-requirements bring-back, **Discovered / proposed requirements** capture in Briefings with Release Gate `include`/`omit`, safety stops (Commit Stop + uncommitted-packet guard, provisional decision gating via `Packet:` + `Built with: <option> (provisional)`, drop-folder `evolve/inbox/<slug>.md` during active builds or parallel sessions, `Session:` collision guard, ~15-requirement packet split at intake, 2-iteration Closing Review cap per slice), read-only cross-repo dependencies (`<repo-path>#<packet>`) with inbox-format handoffs, single build-status ownership after port recovery (`workflow-port-dotnet-rust*.md`), companion [`workflow-evolve-templates.md`](.github/skills/workflow-evolve-templates.md), user guide [`docs/guides/evolve-workflow.md`](docs/guides/evolve-workflow.md) with [`docs/images/evolve-flow.svg`](docs/images/evolve-flow.svg), and explicit 6-step adoption/update instructions in `README.md` § Adopting ([decision record](docs/decisions/evolve-packets-and-gates.md)).
- **Removed `/dream` and legacy `.github/prompts/`** Retired `workflow-dream.md` (plus `.claude/skills/workflow-dream/` and `.cursor/commands/dream.md`), folding `docs/domain/inbox.md` consolidation and history stripping into `/evolve` Stage 5 (`Close slice`) while `reqtrace`, `/review`, and `/docs-repair` cover trace and doc checks. Removed deprecated `.github/prompts/*.prompt.md` files because GitHub Copilot in VS Code natively loads `.github/copilot-instructions.md` and the standardized Agent Skills under `.claude/skills/` without triggering prompt-migration banners. Added NuGet version, download, and MIT shields across `README.md` and all four `PACKAGE_README.md` files.
- **Reader-first reporting & question discipline** Updated `copilot-instructions.md` §4.16 and `tech-reporting.md` so agents never ask internal tool/file plumbing, state the problem and expected consequences (Option A, Option B, doing nothing) concisely for a reader outside code details, group Spec delta requirements by experienceable slices (offering group-by-group chat review above ~8 requirements), and frame deltas and briefings with plain-language "What this is about" / "What changed" and "What happens next" blocks.
- **No time, private data, or decision history** Added `tech-docs.md` § No history (and §4.6/§4.7, `tech-spec.md`, `tech-docs-templates.md`, `tech-reqtrace.md`, `workflow-review.md`, `workflow-requirements.md`, `workflow-plan.md`, `workflow-commit-message.md`, `workflow-port-dotnet-rust-books.md`): forbids dates, clock/relative times, weekdays, and person/account/machine/e-mail names in all written files and commit messages (except software-handled dates, measured durations, and copyright year), forbids decision history in durable docs, requires product-fact `--allow-gap` reasons, rates every hit as a review Error, and strips stray history in `/evolve` Stage 5 ([decision record](docs/decisions/no-time-or-decision-history.md)).
- **Public-repo hygiene & ephemeral `/evolve` state** Moved transient `/evolve` state (`evolve/state.md`) and waiting decision cards (`evolve/open.md`) out of git-tracked `spec/` into a dedicated git-ignored `evolve/` folder (with automatic Stage 0 legacy copy from `spec/state.md`/`spec/open.md`, `evolve/**` added to the Builder guard, and `plans/` / `Q-*` removed from `reqtrace accept --allow-gap` reasons). Public product docs (`README.md`, `docs/**`, `spec/**`) now forbid citing ephemeral workflow folders, `state.md`, `open.md`, or `Q-*` IDs (`tech-docs.md` § Doc set); answered cards land rationale and outcome directly in `docs/decisions/<slug>.md` and/or `spec/` (`tech-reporting.md` § Decision card). Added a public-repo hygiene check to `tech-docs.md` § Sync check and `workflow-review.md` (`Repo` and `Docs project` hunts, catching workstation paths/assumptions, leaked ephemeral files/markers, and leftover source-language symbols in target-language reference/concept docs, with a kit-repo exemption) and published one canonical `.gitignore` contract (always-ignored workflow artifacts vs optional clean-room local-only entries) in [`tech-docs-templates.md`](.github/skills/tech-docs-templates.md#gitignore); [decision record](docs/decisions/public-repo-hygiene.md).
- **New skills** Added [`tech-pyo3.md`](.github/skills/tech-pyo3.md), [`tech-rust-c-abi.md`](.github/skills/tech-rust-c-abi.md), [`tech-rust-plugins.md`](.github/skills/tech-rust-plugins.md), and [`tech-rust-wasm-plugins.md`](.github/skills/tech-rust-wasm-plugins.md) (plus `.claude/skills/tech-*/SKILL.md` pointers, `copilot-instructions.md` §3 triggers, `tech-rust.md` pointers, and `README.md` entries) covering PyO3 Rust-to-Python library bindings (crate split, `Bound` API, `py.detach`, free-threading, Pythonic protocols, exception mapping, GC cycles, `.pyi` stubs, `maturin`), Rust stable C ABI libraries (`cdylib`/`staticlib`, opaque handles, `catch_unwind` panic containment, allocator symmetry, input validation, `cbindgen`, ABI versioning, C/C++ test harnesses), Rust dynamic plugin systems (boundary Decision Gate across native `cdylib`/WASM/IPC/hybrid, thin C-vtable+SDK vs `abi_stable` vs `stabby`, capability negotiation, `Library` drop order, fault isolation, `HostVTable` bridge, fixture `cdylib` tests), and Rust WebAssembly plugins (Component Model / WIT, fuel/epoch & `StoreLimits` sandboxing, deny-by-default WASI, `.cwasm` safety, `InstancePre`, and fixture `.wasm` tests).
- **New skill** Added [`tech-flet.md`](.github/skills/tech-flet.md) (plus `.claude/skills/tech-flet/SKILL.md` pointer, `copilot-instructions.md` §3 trigger, and `README.md` entry) covering Flet 1.x Python UI best practices and dos/don'ts (`ft.run`, declarative `@ft.component` / `@ft.control`, single-threaded `asyncio` loop, session-state isolation, dark-theme tokens, virtualization, upload security, and Contained/Playwright/`flet test` host-safe testing).
- **Review fixes** Resolved workflow-kit review findings: aligned `workflow-dream.md` read-only test boundary (lost markers become findings), unified Done-when proof and `Met ✅` timing before Briefing/Closing Review, added `Closing leftovers` and `Closing briefing` rows to `workflow-review-templates.md`, added missing stage-level `Read … now.` directives, repaired broken anchors and stale `§` citations, fixed `.NET 10` MTP `--solution`/`--project` commands and `tech-python.md`/`tech-playwright.md` reference snippets, deduplicated restated rules and `❗` markers, replaced remaining cyclic Mermaid diagrams in workflow skills with text flows, moved `Start lists`/`Undo` (with sub-second PowerShell UTC mtimes and file-write-tool undo) into `copilot-instructions.md` §4.14, closed the C#/Python private doc-lint review skip loophole, and compacted `workflow-evolve.md` below 20 KB (all 42 `.github/` files within budget).
- **Rule change** `/evolve` now requires the per-step mini review ([step check](.github/skills/workflow-review.md#step-check)
  on at least every new and modified file in the step's diff plus its interaction surface) after **every** plan step,
  including Size M and Size L (`workflow-evolve.md`, `workflow-implement.md`). Before: `/evolve` Size M skipped the
  step check.
- **Rule change** Redefined the `❗` marker in [`tech-instructions.md`](.github/skills/tech-instructions.md#rules) to a
  three-criteria salience rule (irreversible harm/security/host boundary, hard workflow/human gate, or frequent silent
  agent shortcut uncaught by compilers; target ≤ 15 in `copilot-instructions.md`), reducing `❗` markers across the
  kit from 325 to 140 (~130 rule prefixes + meta references) and updating `Kill shot` in §5.1 to cover Section 4 Errors.
- **Compaction & fixes** Compacted all 41 SSOT files under `.github/` into short imperative English (−25.9 %,
  494 KB → 366 KB, bringing 40 of 41 files within size budgets including `copilot-instructions.md` below 24,000 B),
  trimmed always-on `.claude/skills/*/SKILL.md` / `.github/prompts/*.prompt.md` descriptions (−53.4 %) and bootstrap
  files (`AGENTS.md`, `CLAUDE.md`, Cursor/Antigravity rules, −50.9 %), replaced dead-linked `MacAddress` with a
  complete zero-ellipsis `VlanId` worked example in `workflow-port-dotnet-rust-books.md`, normalized CRLF to LF, and
  fixed cross-file drifts (`Stage 5 Final Report` ref, `workflow-commit-message.md` Grill Me form,
  `workflow-docs-repair.md` Mermaid cycle, `tech-reporting.md` `Concept` condition, `workflow-council.md` `## Stages`,
  and `.NET 10` `--treenode-filter` syntax).
- **Rule change** Subagents are optional instead of forbidden: where the tool runs one reliably, the Closing Review
  and a Full, Spec, or Exam council in its Full form run in a
  [fresh context](.github/skills/workflow-review.md#fresh-context). Before: every review and council ran in the
  session that wrote the work.
- **Rule change** Each step gets a [step check](.github/skills/workflow-review.md#step-check) on its diff, its
  callers, and the earlier steps it touches, instead of a full review per step. The Closing Review reuses the final
  test run and re-reviews only fixes; rules a build analyzer enforces are proven by the build. Before: Step {n}R ran
  a full /review after every step.
- **Rule change** A Builder reads the shared plan sections and its own step, not the whole plan; every plan step must
  [stand alone](.github/skills/workflow-plan-templates.md#shared-block). Before: each Builder read the whole plan.
- **Rule change** Builder handoffs hold at most ~5 production files and ~600 lines, go to one Builder per slice where
  the tool allows, and report their build count; the [brief](.github/skills/workflow-evolve.md#builder) names reads,
  commands, a self-check, and the stop rule. Before: one Builder per whole step with a free hand on reading and
  building.
- **Rule change** `/evolve` continues with the next slice in the same session until Gate B; a summarized context
  resumes from `spec/state.md` ([§ Context](.github/skills/workflow-evolve.md#context)). Before: one slice per
  session on context windows up to 200k tokens or unknown.
- **Rule change** The [progress note](.github/skills/tech-reporting.md#progress-note) is a three-line quote block that
  starts with ▶ and says what is left; the full slice or step list prints only at closes and gates. Before: five
  fields with every item after each step.
- **Rule change** A plan step's status lives in the Step Overview only (no Task Checklist, no Shared Block status
  line); `reqtrace check` runs once when a step, stage, or Spec delta closes; Gate B over several slices shows a
  [batch head](.github/skills/tech-reporting.md#batch-head) that links the slice briefings; a touched dream reuses
  the Closing Review's docs results. Before: three status surfaces, a check after each edit, a second full
  briefing, and repeated checks.
- Run the workflows in [Google Antigravity](README.md#google-antigravity-usage-vs-code-extension) (VS Code extension,
  IDE, App, CLI). An always-on rule maps the tools, and `.agents/skills.json` adds the shared `.claude/skills/`
  pointers, so `/workflow-plan` and the other skills work without a second copy.
- **Rule change** Injected `SKILL.md`, `.cursor/commands/*.md`, `.agents/rules/*.md`, and `.cursor/rules/*.mdc` files
  cite repository paths from the repo root in backticks without `../`, preventing workspace-escaping reads and
  Agent Skills sandbox rejections; `.github/prompts/*.prompt.md` uses relative Markdown links inside `.github/`.
  C# line-length formatting commands move from `tech-solution.md` into `tech-csharp.md`.
- Select multiple TUnit classes or methods with [segment alternatives](.github/skills/tech-tunit.md#commands).
- Keep deliberate process crashes [free of OS dialogs](.github/skills/tech-test.md#host-safety) during tests.
- **Rule change** Diagrams are SVG by default. Mermaid stays for a straight chain or simple tree of at most 6 nodes.
  Before: Mermaid for any flow, sequence, or state machine up to 12 nodes.
  [Form by content](.github/skills/tech-docs-templates.md#diagrams).
- **Rule change** Plans and reviews may carry a picture, animated where motion carries the point,
  for structure, data flow, state, timing, or layout. A code snippet stays the default; at most one picture per step
  or finding and 3 per file. Before: plans and reviews drew Mermaid only.
  [When a picture earns its place](.github/skills/tech-docs-templates.md#diagrams).

- **Rule change** The shared line limit is 120 characters, including C#, Rust and Python. C# line-length formatting uses `CSharpStyleChecker` `3.1.0` (`3.*`) directly via `dotnet format analyzers App.csproj --no-restore --diagnostics CSC001` and verifies with `dotnet build App.csproj -c Release --no-restore` (before: separate `Roslynator.Formatting.Analyzers` `RCS0056` package, extra `.editorconfig` keys, and a second `--verify-no-changes` pass). [Commands](.github/skills/tech-csharp.md#line-length-and-formatting).

### Packages

- CSharpStyleChecker 3.1.0 bundles a built-in `CSC001` Roslyn `CodeFixProvider` and multi-pass `FixAllProvider` (`CSharpStyleChecker.CodeFixes.dll` under `analyzers/dotnet/cs/`) wrapping C# code constructs and safe standalone `//` / `///` prose comments behind a fail-closed AST/token/XML-doc/trivia equivalence gate; replaces `Roslynator.Formatting.Analyzers` ([decision record](docs/decisions/csc001-codefix-packaging.md)).
- CSharpStyleChecker 3.0.1 fixes CSC009 false positives when `+` joins interpolated segments in one invariant handler call.
- CSharpStyleChecker 3.0.0 lowers the CSC001 default from 130 to 120 visible characters. Explicit limits still apply.
- Each package releases on its own version line and packs alone: `dotnet pack src/{Project}/{Project}.csproj -c Release`. `Directory.Build.props` sets no shared version; each package ships its own `PACKAGE_README.md` instead of the shared one. Steps: [docs/guides/release-a-package.md](docs/guides/release-a-package.md).
- A dotnet tool package holds exactly what its publish produced: the publish folder is emptied before each publish of a tool. ExitPointGaps 1.1.1 on nuget.org carried seven files of the pre-rename `CoverageGap.Tool`; 1.1.2 ships without them.
- **Rule change** one release path for every package: `dotnet pack src/{Project}/{Project}.csproj -c Release` writes `artifacts/release/{PackageId}.{version}.nupkg`. A build no longer packs, so a Release build leaves released packages alone (before: libraries and the analyzer were packed into `artifacts/` on every Release build). Before the pack builds, each project, project references included, empties its `bin/` output. A Debug pack, `--no-build`, and a pack from an IDE or `dotnet msbuild -t:Pack` stop with an error that names the command. The sample's packed-package check restores from `artifacts/release/` into a private packages folder. `tech-solution.md` § Release packages; [decision record](docs/decisions/release-pack-path.md).
- **Rule change** `tech-csharp.md` and `tech-solution.md`: reference CSharpStyleChecker `2.*` (was `1.*`). A `1.*` reference stays on 1.2.0 and its 160-character default.

### ReqTrace 0.2.0

- `reqtrace syntax [requirement|card|marker|ignore]` prints the spec form the tool reads, with every allowed value; it runs outside a repository too.
- Form fixes quote the line to add or every allowed value and name the `syntax` call; none points to `tech-spec.md`. `check --json` fields are unchanged.
- `tech-reqtrace.md` and `tech-spec.md` name `syntax`; `tech-reqtrace.md` says what to do on 0.1.0. `tech-spec.md` § Layout now names `## User stories` and `## Retired`.

### ReqTrace 0.1.0 (new)

- The dotnet tool `ReqTrace` (`dotnet tool install ReqTrace --version 0.*`, command `reqtrace`). The name `SpecTrace` belongs to an unrelated package on nuget.org.
- `reqtrace` checks the links between requirements, test cards, and tests: closed-world reading of `spec/`, markers in C#, Python, and Rust tests, comparison with the accepted state in `spec/trace.lock`, and test evidence from TRX files. About 80 ms per run on this repository on Windows, 40 ms on Linux. See [`docs/agents.md`](docs/agents.md).
- `/requirements`, `/plan`, `/implement`, `/review`, `/dream`, `/evolve`, the Spec delta, and the briefing use it; `tech-spec.md` § Integrity checks says what it covers, `tech-reqtrace.md` how to set it up, call it, and proceed without it.
- Pilot on ExitPointGaps: four exit-code behaviors are traced end to end.
- New `tech-reqtrace.md`, loaded with `tech-spec.md`: how to call the tool in this repository and in others, one-time setup as a local dotnet tool (install only after approval, exact version, `dotnet tool restore` on a fresh clone), which command runs at which workflow moment, exit codes, what to do and never do per rule, test evidence from TRX (.NET only), and the ignore list. `docs/agents.md` stays the product reference.
- **Rule change** every person's approval records the accepted state: `/requirements` approval of the Spec delta and `/plan` approval now set their entries `active` and run `reqtrace accept --allow-gap "<where the proof follows>"`; Gate A passes `--allow-gap` (before: plain `accept`, which refused new entries without tests); Gate B and an `accept` reply to the `/implement` run report record the new test markers, so a later deleted test is an error instead of an open gap. Entries are `proposed` until that approval (before: until Gate A only).
- `/plan` runs `reqtrace check` after writing cards and `show` before changing one; `/implement` step 9 and Stage 3 check with test evidence; `/review` treats exit `2` as a check that did not run and never accepts; `/dream` never accepts and leaves C3 of its own rewording to the next review.

### Workflow kit

- **Rule change** tooltips close when the pointer leaves (`tech-web.md` § Icons and tooltips): a tooltip stays open while the
  pointer rests on the element or on the tooltip itself, and closes when the pointer leaves both, when focus leaves the element,
  and on `Escape` (before: “stays open while pointed at” named only `Escape` as a close). `tech-playwright.md` § Specs asserts
  each of these per tooltip implementation, and the `/review` **UI** hunt checks them.
- **Rule change** architecture from the first slice ([decision record](docs/decisions/evolve-architecture-gate.md); `workflow-evolve.md` Stage 2, Gate A, Stage 4; `tech-docs.md` § Doc set,
  § Diagrams; `tech-docs-templates.md` § docs/architecture.md): the `/evolve` Spec delta has a new **Architecture** line with the
  planned components, their **May depend on** entries, a link to a component diagram, and each choice with its rejected options; Gate A
  approves it. A component or dependency the approved line lacks becomes a decision card. The plan step that builds a component
  writes its Overview row, section, diagram edges, and decision records; the first slice creates `README.md` and
  `docs/architecture.md` (before: a missing architecture doc only pointed to `/docs-repair`). `docs/architecture.md` now needs a
  component diagram from 2 components on, with exactly the **May depend on** arrows in rows by dependency depth, and a flow
  diagram for each flow of more than 3 steps or across components (before: diagrams were optional). Architecture diagrams and
  their Spec delta draft are hand-written SVG, never Mermaid, because Mermaid's own layout grows wide and tall with crossing
  edges. This repository's own [component diagram](docs/images/components.svg) follows the rule. The Builder handoff check, the review **Docs** hunt, and
  `/dream` check them; a missing `README.md` or `docs/architecture.md` in a project with code is an Error. The Gate B briefing
  shows the component diagram after the batch. An architecture change is no longer size S.
- **Rule change** Spec council ([decision record](docs/decisions/spec-council.md); `workflow-council.md` § Spec, new Spec mode): every draft Spec delta and every Full-mode
  requirement set gets a Full council before a person approves it. The Skeptic walks thirteen gap classes per area (errors,
  limits, security and privacy, concurrency, lifecycle, states, data, people, operation, agent access, consistency,
  testability, architecture); the chairman answers **Complete** or **Gaps found** and gives each gap one action: `add`,
  `fix`, `ask`, or `out`. `/requirements` runs it as Stage 8 after Coverage; `/evolve` runs it in Stage 2 on the whole draft,
  test cards and the **Architecture** line included, and again when a Gate A change adds a requirement, changes the scope, or
  changes the architecture. The Spec delta has a new **Council** line; no Spec delta reaches approval without it (before: no
  multi-view check ran before Gate A; the Sweep in `/plan` came after approval).
- The four doc mechanisms every language skill defines (doc comment form, checked link, section marker, doc lint) move from
  `tech-docs.md` § Language contract to `tech-instructions.md` § New language skill: only someone who writes a language skill
  needs them, and `tech-docs.md` loads on almost every run.
- The decision records in `docs/decisions/` are back. The commit for compact web UIs deleted all seven while README,
  CHANGELOG, and `docs/architecture.md` still linked them; they are restored unchanged, except that
  [evolve-builder](docs/decisions/evolve-builder.md) names the new docs check of the handoff and
  [requirements-driven-loop](docs/decisions/requirements-driven-loop.md) records why `workflow-evolve.md` stays above the
  20 KB workflow budget. The [compact web UI record](docs/decisions/compact-web-ui.md) that the CHANGELOG already linked is
  written for the first time.
- **Rule change** Section 4.7 allows .NET 10+ file-based C# apps for one-off tasks when they make the logic clearer.
  See the [runnable example with top-level statements](.github/copilot-instructions.md#47-repository).

- OpenAI Codex in VS Code uses [`AGENTS.md`](AGENTS.md) and the [`$repo-workflow` skill](.agents/skills/repo-workflow/SKILL.md)
  for the central workflows and technology skills. See [Codex usage](README.md#codex-usage-vs-code-extension).

- **Rule change** compact product web UIs (`tech-web.md`, Section 4.8; [decision record](docs/decisions/compact-web-ui.md)): a data UI is compact by default, also on a phone, and chrome stays under a quarter of the phone height. New § Density holds one scale for mouse and finger (body text 12–13 px, one-line rows 24 / 36 px, controls 28 / 40 px), written once as `rem` tokens; the pointer class picks the size, never the screen width. Targets are at least 24 × 24 px with a mouse and 40 × 40 px with a finger (was 44 × 44). Actions in toolbars, headers, and list entries are icon buttons with a tooltip; a component takes header actions as declared tools, not as a markup slot; every shortened text shows its full value in a tooltip up to 600 characters or 12 lines. A list of things with a state is a list of entries with a state mark; a phone card has a title and one or two lines, never one label–value line per column (§ Tables is now § Lists and tables). Every color is a token. The dark theme is low in contrast and desaturated: the page lies on a very dark gray (`#121212` to `#202020`), never on black; a text or mark color has a channel spread of at most 128 and a contrast of 4.5:1 to 13:1; one test walks every token. A light theme ships only on request and then with a way to switch between the themes; when the user did not say how the theme is chosen, the agent asks. `tech-playwright.md` asserts the finger sizes with touch emulation. `/plan` names the mockup page per step, `/review` checks content parity with it, and replacing a mockup pattern is Decision class. `/requirements` writes no requirement per look detail and never drops a presentation rule that changes use.
- **Rule change** host safety for tests (`tech-test.md` § Host safety, Section 4.5): a test run leaves the machine usable and unchanged. Each test is classified by its effect on the host: Contained (allowed), Visible (window, dialog, notification, focus, headed browser), Global (clipboard, registry, settings, environment variables, files outside the temp directory, system time), or Heavy (over the resource budget). A Visible, Global, or Heavy test is a decision for the person: fake only, an opt-in host test that runs only when a person starts it by name, a demo, or no proof; no automated test is a valid answer. `/plan` asks it as the new Grill Me topic **Host**; `/evolve` lists it on the new Spec delta line **Host effects** for Gate A; the Builder may not write one unapproved; `/review` files an unapproved one as an Error. Product code never switches behavior for a test through an environment variable, and a test never sets one in its own process. Resource budget: at most half the logical cores in processes the tests start, at most 4 browsers, the app under test started once per run or class, every started process with a timeout and a process-tree kill in teardown. Opt-in and caps per stack: TUnit `[Explicit]` and `[assembly: ParallelLimiter<HostProcessLimit>]`, pytest `host` marker and a capped `-n`, Rust `#[ignore]` and `--test-threads`. Playwright runs headless in agent runs and the default run; headed only when a person asks to watch (also the fallback without a browser tool, Section 4.8). Before, tests could open windows, overwrite the clipboard, and start enough processes in parallel to exhaust memory.
- **Rule change** diagrams (`tech-docs-templates.md` § Diagrams, loaded before drawing a diagram; Section 4.6): a diagram is Mermaid `TD` for a flow, sequence, state machine, or dependency graph of up to 12 nodes, or an SVG file for layers, layout, annotated pictures, data charts, timelines, and comparisons. Project docs (`README.md`, `docs/**`) prefer SVG when the picture needs more than boxes and arrows; plans and reviews default to Mermaid; briefings (`tech-reporting.md` § Briefing) and illustrations may use SVG. SVG form: hand-written, `docs/images/<slug>.svg`, `viewBox`, `<title>` and `<desc>`, dark-mode colors, real chart data, and no script, `foreignObject`, external reference, or raster. An SVG may animate when the motion carries meaning: CSS `@keyframes` only, the still frame under `prefers-reduced-motion` shows the complete message, one cycle at most 10 s. `/illustrate` gains an SVG-only output (`illustrations/<slug>.svg`) for an Insight that needs neither input nor controls. ASCII art stays forbidden. Before, Mermaid was the only allowed form. A stale diagram or a broken SVG form is an Error in the docs review.
- `/evolve all` (or "build all slices in one go") builds every queued slice in one run: no stop between slices, one Gate B when no slice is queued or in progress, open cards shown in full there. Gate A still stops. Recorded as `Run: all` in `spec/state.md`; Gate B accept resets it to `slice`. A context that runs out stops with `budget` and continues with `/evolve resume`. Default behavior (one slice per session on small context windows, Gate B after 3 slices) is unchanged.
- Size budgets: `copilot-instructions.md` 24 KB (was 22 KB); `tech-reporting.md` 15 KB (was 12 KB).
- **Rule change** progress notes (`tech-reporting.md` § Progress note): a five-line chat message with what works now and the check that ran, every item in scope with its status, the next step, and open questions with the next human stop. `/implement` prints one after each step or finding. `/evolve` also prints one after resume, Gate A approval, red card tests, a blocked slice, and each finished slice, and lists slices instead of steps. Before, the person saw nothing between Gate A and Gate B, and `/implement` nothing before its run report. `spec/state.md` **Queue** lines now carry a status mark, and finished slices stay listed until Gate B accept; **Position** names the plan step. A line without a mark reads as queued. The run report's **Outcome** shows every slice and the count of met requirements.
- **Rule change** two test layers (`tech-test.md` § Two layers, Section 4.5): test cards stay the minimum agreed from the requirements; each step and finding fix now must also add code tests derived from the code it wrote: every branch, error path, parameter guard, loop 0/1/2, overflow guard, state transition, limit, and thread-safety or allocation claim of each new or changed member, booked in a `Code tests:` ledger line. Before, such tests were only allowed. `/implement` Stage 2 item 3 and Stage 3, `/evolve` size S and Builder handoff check, and the `/review` **Tests** hunt check them. A code test that shows user-visible behavior no requirement names goes to the person (run report or next Spec delta). New terms Card test and Code test in §5.1.
- `/evolve` hands M and L plan steps to a Builder subagent on a cheaper model where the tool allows it; the session (Lead) plans, writes the test cards, checks every handoff (diff against the brief, each test against its card, `Verify` again, the model the Builder ran on), and reviews. The model is named in the request or asked once in the first Spec delta, and kept as `Builder:` in `spec/state.md`. New terms Lead and Builder in §5.1; [decision record](docs/decisions/evolve-builder.md).
- **Rule change** Section 4.1 and `tech-spec.md`: a test may carry the one marker of its test card. Production code still may not hold IDs. The card field `Code` is replaced by the marker. Requirements gain a required `Proof` field (`test`, `demo`, `review`, `waived`).

- New `/evolve` (`workflow-evolve.md`): continuous requirements-driven development with three human gates (Spec, Escalation, Release), work sized S, M, or L, tests first, proof as a user, and state in `spec/state.md`.
- New `/dream` (`workflow-dream.md`): consolidates domain knowledge, requirements, and test content and repairs the trace; never changes production code.
- New `tech-spec.md`: tracked `spec/` per area, stable IDs, requirement entries, test cards, one-home trace to code, integrity checks I1–I11, rules for editing shared knowledge, domain knowledge in `docs/domain/` with index and inbox.
- New `tech-reporting.md`: reader-first rules, attention marks, length budgets, decision cards, blocker form, Spec delta, briefing, run report. Blocker and run report forms move here from Section 4.16.
- New `tech-agent-access.md` and Section 4.18: every application has an agent surface unless a requirement waives it.
- New `tech-sweep.md`: views and Sweep move out of `workflow-council.md`, so `/plan` and `/review` no longer load the council skill.
- New `workflow-plan-templates.md` and `workflow-review-templates.md`: templates load at the writing stage.
- **Rule change** Section 4.16: every open point is Covered, Detail, Assumption, or Decision. Only Decision reaches a person, and other work continues. Grill Me asks Decision-class points only.
- **Rule change** Section 1: out-of-scope discoveries are recorded and the run continues, unless the scope depends on them.
- **Rule change** Section 3: print `Loaded: <skills>` before the first edit; read a skill again when it cannot be quoted.
- New Section 4.17 Context budget. New rule in Section 4.5: never delete or weaken a test to get green. Section 6: `/implement` also runs inside `/evolve` after Gate A.
- **Rule change** `/requirements`: requirements live per area in `spec/`, not per task in `requirements/req_<slug>.md`; Full and Delta mode; each entry is checked against the existing spec; test cards move from the plan to `spec/tests/`.
- **Rule change** the briefing is a reviewer’s guide: a one-screen head, a **Concept** section (the idea, a type-and-data-flow diagram, one row per new or changed type with its role, why it exists, and which similar type it must not be confused with), and a structured card with a reduced code snippet per file marked Judge or Sample. Routine files get one table row. Attention marks are the words Judge, Sample, and Routine; red, yellow, and green symbols are not used, because red reads as a failure.
- **Rule change** `tech-web.md`: breakpoints are 744, 1280, 1920, 2560 (were 768, 1024, 1280), floor test at 320 × 568; width policy per page type; tables become card lists and never scroll horizontally; overflow rules; icon language with tooltips, including keyboard and touch. `tech-playwright.md` asserts overflow at each viewport.
- `copilot-instructions.md` falls from 30 KB to about 22 KB: limit details move to `tech-limits.md` § Principles, and UI and doc details to their skills. `workflow-plan.md` falls from 28 KB to 11 KB plus 14 KB of templates, and `workflow-review.md` from 30 KB to 16 KB plus 8 KB of templates.
- **Rule change** `tech-instructions.md`: a workflow skill loads once for its task, so precision wins over size there. Budgets rise to 20 KB per workflow skill and 16 KB per templates companion. Every step leaves a checkable trace; every demanded artifact section has a template or a filled example; a term that draws a line gets a decision rule with one example per side; a table cell that only names a topic is not a rule.
- **Rule change** `/plan`: Grill Me records one line per topic in the Context Anchor **Topics** (`n/a — why` included); a topic without a line was not walked. The topic table says what to settle per topic. Test cards cover each applicable class per behavior or name an `Out`. `workflow-plan-templates.md` gains a filled step as worked example, a Wrong `How`, and templates for the Context Anchor, Slices, Edge Cases and Risks, `C{n}`, and the Task Checklist.
- **Rule change** `/review`: Category Rules decide the bucket by four ordered questions with an example each, and define High, Medium, and Low for Errors and Performance findings. Cosmetic means the fix changes no content (form only: order, layout, wording); which rule was missed does not decide the bucket. Templates for **Scope** and **Test Execution**; a bucket section without findings says `none`.
- `/implement`: each Stage 2 item names its trace (status surfaces, Deviation record, ticked Acceptance boxes, domain page); an `After` that cannot work as written is a Deviation or needs approval; four Wrong/Right pairs for the common shortcuts.
- `/requirements`: examples for splitting and keeping entries, for conflict versus narrower entry, and for Decision versus Assumption.
- `/evolve`: a filled `spec/state.md` with one **Queue** line per slice, a worked intake example, only explicit words approve at Gate A, the expected reason of a failing first test, size S reviews until clean, proof as a user also for libraries, and what Gate B shows in chat.
- `tech-instructions.md`: size budgets, a named load in the stage that needs it, a rule for when an example earns its place, and new coupling rows. A compaction keeps sentences that exclude a known shortcut, the examples inside a definition, and the check keywords of a check table; a pointer never replaces a checklist.
- Compaction check of `/plan`, `/review`, `/implement`, `/requirements`, and `copilot-instructions.md` against their previous text: the review hunts Security, Races, Correctness, Repo, Debug, Consistency, and Docs project name their check points again; `/implement` again forbids ticking `Met` because `How` alluded to the outcome and stopping “Review until clean” at zero Errors; Section 4.6 lists which documents are English, workflow folders included.
- **Rule change** Section 4.16: a question to a person states what it is about in plain words, what happens today with a concrete example, why it matters, and what each option gives the reader; four checks run before sending, with a Wrong/Right pair. `tech-reporting.md`: **Needs you**, the Spec delta, and Gate E show each decision in full; a link or ID alone is incomplete.
- **Rule change** `/illustrate`: a teaching design and storyboard come first; every motion shows a state change of the subject; forms per subject; interaction changes the outcome; the illustration simulates real logic; visual rules; teaching checks (Mute, Freeze, Replace, Insight, Real data) and an assert that stepping changes displayed values.
- `tech-csharp.md`, `tech-rust.md`, `tech-python.md` compacted: examples that repeated their rule removed or shortened. No rule removed. The limit comment example moves to `tech-limits.md`.
- Fix: `tech-rust.md` and `tech-python.md` no longer recommend host-derived limit defaults, which `tech-limits.md` forbids.
- New rule in `tech-csharp.md`: classes and structs whose construction only stores its parameters use a primary constructor; construction that must run a statement, such as a guard, keeps an explicit constructor.
- **Removed** `/complex-task` and `/review-loop`. Use `/evolve`, or `/plan` then `/implement`. `/implement` keeps its step reviews and Closing Review; `/docs-repair` and the Rust port workflows use the new `workflow-implement.md` § Review until clean.
- **Rule change** the maximum line length falls from 160 to 130 for C#, Rust, and Python. CSC001 defaults to 130 ([CSharpStyleChecker changelog](src/CSharpStyleChecker/CHANGELOG.md)).
- New `tech-solution.md` § Vulnerable packages: how to fix NU1901–NU1904 restore failures for direct and transitive packages, and which audit switches never to touch.
- **Rule change** `tech-csharp.md`: SIMD code branches widest first, `Vector512` → `Vector256` → `Vector128` → scalar, each width on its `IsHardwareAccelerated`.

## 1.2.0

Package release notes (full detail):

| Package | Version | Changelog |
|---------|---------|-----------|
| CSharpStyleChecker | 1.2.0 | [src/CSharpStyleChecker/CHANGELOG.md](src/CSharpStyleChecker/CHANGELOG.md) |
| ExitPointGaps | 1.1.1 | [src/ExitPointGaps/CHANGELOG.md](src/ExitPointGaps/CHANGELOG.md) |
| InvariantStringHelper | 1.0.0 (new) | [src/InvariantStringHelper/CHANGELOG.md](src/InvariantStringHelper/CHANGELOG.md) |

### Workflow kit

- `tech-solution.md` § Raising a diagnostic to error: raise single diagnostics by ID in the root `.editorconfig`, never by category or analysis level. `IDE0005` (unnecessary using) becomes an error; it can miss unused `global using` entries, so `/review` still checks `GlobalUsings.cs` for unused entries and order.
- **Rule change** `tech-solution.md` § Raising a diagnostic to error: every project raises `IDE0051` (private member never used), `IDE0052` (private member never read), `IDE0059` (unnecessary assignment), and `IDE0060` (unused parameter, also on public and protected methods through `dotnet_code_quality_unused_parameters = all`) to error. Unused locals and unused or never assigned fields already fail through `TreatWarningsAsErrors`. The fix is to delete the unused item with its call-site arguments, docs, and tests, never to suppress it (before: unused members and parameters passed the build).
- New `tech-limits.md` (loads on a trust-boundary limit in scope, Section 3 row): the limits mechanism for every technology, the decisions each project makes (no numbers in the kit), the audit as part of `/review`, and the reference implementations. The Limits bullet of `tech-csharp.md` names the packages `NetworkInspector.Limits` and `NetworkInspector.Settings`; `tech-rust.md` and `tech-python.md` say that none exists yet. New term `Limit definition`.
- `copilot-instructions.md` Section 4.2: when a project chose no posture for a limit, the default is secure by default (active, finite, never tighter than the host handles); "Neither wins by rule" is removed. The bullet that keeps a ceiling out of end-user reach stays: it is a decision of the application.
- `tech-test.md`: the limit test cases include `off` when the mechanism offers it.
- `workflow-review.md`: a Limits hunt. A bare bound at a trust boundary is an Error; a review whose scope names the audit classifies every bound and writes the register in a tracked document. The Security bullet points to `tech-limits.md` and `copilot-instructions.md` Section 4.2.
- `workflow-plan.md` Stage 1: check every existing member the plan names against the code by name; a snippet that calls a missing member is a gap. Stage 3: the limits topic names the register and the policy slots of `tech-limits.md`.
- `tech-test.md` § Allocation tests: measure in several rounds and assert on the smallest round.
- `tech-solution.md` § CSharpStyleChecker: build every touched project with the checker enabled and read all checker output for the touched files.
- `tech-limits.md`: fix each default as one number for the reference machine of the project; never derive a default from the memory or the processors at run time. The slot "Memory budget of all derived shares" and the exact-integer share rule are removed; the limit tests and the catalog test no longer name a machine or a budget. The C# reference implementation lists the live holder, the unit parts, and the duplicate check.- `tech-csharp.md` Limits bullet: one fixed default per limit for the reference machine instead of defaults derived from `GC.GetGCMemoryInfo()` and `Environment.ProcessorCount`; the example comment no longer calls a fixed constant the rejected option.- `docs/decisions/limits-mechanism.md`: the memory budget leaves the slot list; rejected option added: defaults derived from the machine.
- `tech-csharp.md` Limits bullet: one fixed default per limit for the reference machine instead of defaults derived from `GC.GetGCMemoryInfo()` and `Environment.ProcessorCount`; the example comment no longer calls a fixed constant the rejected option.
- `docs/decisions/limits-mechanism.md`: the memory budget leaves the slot list; rejected option added: defaults derived from the machine.

### InvariantStringHelper (new, 1.0.0)

- `Invariant($"…")` formats an interpolated string under the invariant culture and allocates only the result string. Targets `net6.0` and `net10.0`; no dependencies; `netstandard2.0` is not supported.

### CSharpStyleChecker

- **Breaking:** on .NET 6 and later CSC009 now reports `FormattableString.Invariant($"…")` and `Invariant($"…")` imported through `using static System.FormattableString;`; 1.1.0 accepted both. Reference InvariantStringHelper and change the one `using` to `global using static InvariantStringHelper.InvariantText;`; the call sites stay. `string.Create(CultureInfo.InvariantCulture, $"…")` is also accepted. `netstandard2.0` projects are unaffected.
- **Update required for projects that use InvariantStringHelper:** CSharpStyleChecker 1.1.0 reports the helper's `Invariant($"…")` as CSC009 and recommends the very call it rejects. 1.2.0 accepts the helper (recognized by symbol, not by name) and its CSC009 messages on .NET 6 and later recommend the package; `string.Create` stays accepted but is no longer suggested.
- The advice follows what the compilation can do, not the project's name: the package is recommended only on .NET 6 and later with C# 10 or later. `netstandard2.0`, `netstandard2.1`, .NET Framework, .NET 5, and a .NET 6 project pinned to C# 9 keep `FormattableString.Invariant`, and CSC009 names it there.
- Fix: an interpolated string in parentheses as a handler argument is no longer reported.

### ExitPointGaps

- Uses `Invariant($"…")` from InvariantStringHelper (was `FormattableString.Invariant`); the tool package ships the helper assembly. CLI surface and schema unchanged.

## 1.1.0

Package release notes (full detail):

| Package | Changelog |
|---------|-----------|
| CSharpStyleChecker | [src/CSharpStyleChecker/CHANGELOG.md](src/CSharpStyleChecker/CHANGELOG.md) |
| ExitPointGaps | [src/ExitPointGaps/CHANGELOG.md](src/ExitPointGaps/CHANGELOG.md) |

### CSharpStyleChecker

- **CSC009** (new): bare interpolated strings and culture-sensitive `ToString` require invariant culture (`Invariant($"…")`, `string.Create` / `StringBuilder.Append` with `CultureInfo.InvariantCulture`).
- **CSC001–CSC008** coverage and masking fixes (verbatim/raw string line length, more `var` sites, `ValueTask` / `WaitAll` / `WaitAny`, indexers, `[ExcludeFromCodeCoverage]` no longer waives CSC006).
- Repo clone: no nested MSBuild of the checker per `CoreCompile`; `ExitPoints.dll` wired as analyzer dependency after project references resolve.

### ExitPointGaps

- Builds clean under CSC009 (`Invariant($"…")`).
- Exit-point collection: `ExitPointEntry` is a `readonly record struct`; `Collect` takes optional `CancellationToken`; ternary groups use `QuestionToken`.
- CLI surface unchanged (`run` / `plan`, schema v3).

### Agent workflow

- Section 4.6 holds the documentation rules itself; `tech-docs.md` adds details and checks:
  - **Doc set:** `README.md` and `docs/architecture.md` are the minimum. `docs/concepts.md` (ideas of the solution across components), `docs/domain.md` (problem world: glossary, rules with source, external facts), and decision records in `docs/decisions/` are created with their first fact. Each has a one-line test for what belongs there.
  - **Reading tiers:** agents always read the README and the one-screen architecture **Overview**, then only the component sections in scope and the concept, domain, and decision entries for the task’s terms. Context stays small.
  - **Architecture as a contract:** the Overview lists allowed dependencies. A broken boundary, dependency, flow, or invariant needs user agreement, an architecture update, and a decision record; otherwise it is a defect.
  - **Docs move with code:** knowledge learned in a run lands in its home in the same run. **Impact search** before an edit, **Sync check** before ✅.
  - **Doc comments:** on every type and member, private included, stating the contract.
  - **References:** **Related** links only items bound in meaning, items this one depends on, and items easy to forget; never call sites. Couplings the compiler cannot check get `Sync:` at both ends, and the architecture component section names them under **Easy to miss**. No separate navigation file.
  - **Inline comments:** why and flow, never obvious syntax; tags `Invariant:`, `Perf:`, `Security:`, `Sync:`; no history; no file header; named sections in large files.
  - **Language contract:** every language skill defines its doc form, checked link, section marker, and doc lint.
  - **Templates:** `tech-docs-templates.md` holds README, architecture (Overview plus component sections), concepts, domain, decision record, and guide.
- The C#, Rust, and Python skills add the mechanism:
  - C#: XML docs with `<seealso cref>` on every member.
  - Rust: `# Related` sections, `missing_docs_in_private_items`, and `rustdoc::broken_intra_doc_links`.
  - Python: `Related:` docstring sections and private docstrings.
  - Section markers: `#region` / `// region:` / `# region`. Sections group members by content (one responsibility or flow stage with its state and helpers), never by member kind; C# drops the fixed `Fields` / `Lifecycle` / `Public API` / `Private helpers` regions.
  - Skill examples use a neutral invoice-import domain instead of the repository’s own tools.
- `.gitignore` adds `/illustrations/` and `/docs-repair/` to the ignored workflow history (`/plans/`, `/councils/`, `/reviews/`).
- New `/docs-repair` (`workflow-docs-repair.md`) for existing projects. It inventories docs and code units and audits each unit’s claims against code and tests. Drift is classified (`doc-stale`, `doc-missing`, `doc-misplaced`, `doc-orphan`, `comment-stale`, `code-drift`, `conflict`, `why-unknown`). Doc-side drift is fixed when the evidence decides. Self-contained `DRIFT-<AREA>-<TOPIC>` decision cards go to a person when it does not. Code-side fixes go to `/implement` as findings. The workflow backfills doc comments with Related links, the architecture Overview and component sections, concepts, and the domain doc. It keeps a resumable ledger in `docs-repair/<slug>.md`; durable answers move to `docs/`.
- Section 4.16 becomes **Run reports, blockers, and questions**:
  - **Run report:** every run of an editing workflow (`/implement`, `/review-loop`, `/complex-task`, `/docs-repair`, `/port-dotnet-rust-loop`) ends with the same report on every exit: Outcome, **Not done** (first, never in passing), Needs you, Problems, Deviations. Empty sections say `none`. It replaces the implement Open-Items Report.
  - **Blocker kinds:** a requirement not met, a conflict, and a failed check each state what a person needs to judge them (Done-when and observation; both sides quoted and the side followed; command and key output).
  - **Question form:** context starts with the task and where the run stands; options are suggestions, and a free-text answer is always possible. A choice tool without free text is not used; the question goes to chat. The `/plan` and `/requirements` Grill Me templates follow it.
- Status legend (Section 5) adds `🚧` **Started / In progress**. `⚠️` now means only at risk or blocked. `/implement`, `/review-loop`, and `/complex-task` set `🚧` when work on an item starts, `⚠️` only when a blocker stops it, and resume at `⚠️`, then `🚧`, then `⬜`.
- `/plan`: Stage 1 reads the docs in tiers and runs the Impact search. A design that breaks the architecture is a Grill Me question. Every step has a required `Docs` field. Target Solution has a **Doc delta**. Coverage adds a doc check.
- `/implement`: per step: edit → docs → Sync check → `Verify` → Step `{n}R`, scoped to the step’s change, which may reuse the step’s `Verify` run. The automatic Closing Exam is replaced by one full-scope **Closing Review** (`reviews/review_<slug>-closing_<n>.md`). It adds the Closing hunts: requirements end to end, “Verify proves”, leftovers, and briefing claims. Exam runs only on request after the Closing Review. `/complex-task` and `/council` follow.
- `/review`: a **Docs** hunt runs the Sync check and checks architecture conformance (a silent break is an Error even when the code works); Summary Checks splits `Docs` into `Docs code` and `Docs project` and adds `Closing requirements` and `Closing verify`.
- New `tech-instructions.md`: authoring rules for instructions and skills (imperative one-rule bullets, one home per rule, compaction without lost rules) and the workflow-kit change-coupling table. `copilot-instructions.md` is compacted: duplicate rules are merged, and no rule was dropped.
- This repository has an [architecture doc](docs/architecture.md) with an Overview and **Easy to miss** couplings per component.
- Plan test content IDs are `TEST-<AREA>-<TOPIC>`. The ID names the case.
  A case that proves a requirement reuses that requirement’s area and, when
  it is that one claim, its topic (`REQ-EXPORT-NO-DUPLICATE` →
  `TEST-EXPORT-NO-DUPLICATE`).
- `/plan` writes **API and interfaces** immediately before the steps: schematic snippets of the public API and of interfaces, traits, or equivalent contract types.
- `/review` Summary is structured: release line, counts, a findings table, a checks table (one row per hunt), and a priority list.
- `/review` Summary **Findings** has a Status column (Section 5 legend). A new
  review starts each row at `⬜`. `/implement` sets that cell and the finding
  Status line together (`🚧` before the edit, `⚠️` when a blocker stops it, `✅` after Verify). **Release**
  and **Counts** stay the review-time verdict. A deferred finding stays `⬜`.
- `/requirements` IDs are `REQ-<AREA>-<TOPIC>` (the ID names the subject). The artifact is an atomic, contradiction-free list. Headings, context, and notes do not get IDs.
- Plan and review artifacts welcome extra illustrative code. Plans prefer snippets over a prose-only `How` or Target Solution. Review findings keep fenced Problem/Fix (before/after) as the primary handoff.
- Section 4.6: file references in plans, briefings, reviews (and other non-temp docs) are clickable Markdown links with a relative target that opens. Bare backticks and absolute paths are not enough.
- `/implement` ends every run, complete or not, with the run report in chat (Stage 6, Section 4.16), each item linked. The briefing mirrors it in **Open**. `/complex-task` and `/review-loop` report once at their end or first stop.
- `/plan` writes **Expected Experience** directly after Step Overview: one `Result` block, or one block per phase that aggregates the step Experience (`Steps`, `After this phase a person can`, `They should see`, `How to try`, `Not yet`). `/implement` runs the phase `How to try` at phase close.
- Plan Step Overview, Task Checklist, and Test cases index link to the step and test blocks. `/review` Findings Overview, Summary **Findings**, and **Priority** link each finding ID to its block.
- Section 4.2 **Trust-boundary limits**: each limit names its threat; host-dependent values are configurable with a validated range and owner (code, operator, end user); each limit is labeled **secure by default** or **open by default** with a reason; end-user settings explain what, why, unit, range, default, and risk; a hit limit is a named error. Every security decision is commented where the code enforces it (threat, mitigation, rejected alternative, residual risk). `/requirements`, `/plan` (limits table in Target Solution), `/review`, council Skeptic, `tech-test.md`, `tech-web.md` (limit settings), and the C#, Rust, and Python skills follow it.
- Section 4.12 becomes **API Design and Misuse Prevention** and covers public and internal APIs. Goal: the caller cannot use an API wrongly, and the whole API set gives one clear way to do each task.
  - An API that can be misused is an Error. Preferred order: misuse does not compile; misuse is obviously wrong at the call site; misuse fails at run time with a named error. Named misuse sources: arguments that compile in the wrong order, flags that do not read at the call site, an unenforced call order, hidden effect or cost behind a property or getter-shaped name, a name with two meanings or look-alike names with different behavior, a surprising default, ownership the signature does not show.
  - **State-dependent use is the last resort.** Prefer stateless operations or types that encode the state. When it is unavoidable, the plan says why, each member documents its valid states, and a call in the wrong state fails with a named error.
  - **Coherent API:** the API set has no contradictions. Before adding an API, the existing ones for the same or a close task are extended or generalized. A parallel path (overload, wrapper, alias, sync/async pair, old and new shape) needs a caller need the existing path cannot meet and is weighed in Grill Me. Siblings share naming, parameter order, defaults, and error form; one word means one thing.
  - **Narrow surface:** no public member, parameter, or extension point without a named caller need.
  - **No type explosion:** misuse is fixed with the cheapest means first (clear name, named argument, parameter order, keyword-only). A new type needs an invariant, a third value or mutually exclusive choice, or use across several APIs; never one type per parameter or per `bool`. A single `bool` named for what `true` does is fine.
  - **Call-site test:** planning and review write the intended call and the most likely wrong call; the wrong call must not compile or must fail by name.
  - `/review` adds an **API** hunt that also covers pre-existing code in the reviewed files: call-site test, misuse sources, state dependence (avoidable = Error), parallel paths (different behavior or a new unweighed path is an Error, pre-existing redundancy a Refactoring), drift between siblings, surface. The Fix names the path that stays, how the others map onto it, and whether public callers break.
  - `/plan` asks whether a new API extends an existing one or adds a parallel path, and **API and interfaces** lists each likely wrong call with how it is rejected and the valid states of state-dependent members. `/implement` Align checks those lines and adds no unlisted API. `tech-test.md` requires a test per documented wrong call.
  - The C#, Rust, and Python skills add the mechanism (options type over overload ladders, clearly named `bool` parameters stay allowed, enums only for mutually exclusive choices, distinct types for same-typed parameters only for domain values with an invariant, typestate or factory instead of state-guarded members, cheap getters). The council Outsider flags two ways to do one task and calls that are easy to get wrong.
- Chat handover is not global. Each workflow skill’s Completion (or Output Modes) defines the ending.
- `/review-loop` default is full clean: remediate every bucket, then stop only when the latest review has zero open findings (or explicit deferrals). `/complex-task` still defers Cosmetic, Refactoring, and Performance so the plan can finish and Exam can run.
- `/review` file mode is the default for standalone `/review` as well as
  `/review-loop` and `/complex-task`. Chat-only only when the user says
  `chat only` / `ohne Review-Datei`.
- `/illustrate`: if the user allows libraries, download pinned allowlist files
  into `vendor/` at create time. Shipped HTML uses relative paths only and works
  offline (no CDN). Playwright verifies during create; it is not part of the
  illustration. Illustrations are not product web UIs: not responsive-by-default,
  and `tech-web.md` does not apply.
- README does not publish instruction line counts (they go stale). Terms (Grill Me,
  Step `{n}R`, Shared Block, MTP, …) live in `copilot-instructions.md` §5.1.
- `/review` Perspective Sweep is two views (Skeptic, Outsider). Plan Sweep stays
  five views. Do not paste the plan fence into a review file.
- Tool commands that set env vars show Unix (`NAME=value`) and PowerShell
  (`$env:NAME = "value"`). Illustration Verify uses the stack CLI in
  `tech-playwright.md`, not a `pnpm`-only fence.
- `tech-rust.md` UTF-8 console sample has `// SAFETY:` on the `unsafe` block.
- `tech-blazor.md` `[EditorRequired]` sample uses `required string` with no
  empty-string default.
- `/commit-message` writes a complete English message to `commit_message.md` and stops. Git commit/push after that file is out of scope.
- `/review` is a skeptical auditor new to the project: trust nothing, hunt the hair in the soup, check with absolute precision. Findings lock `How` plus Problem/Fix for a weaker agent. Ignore existing `reviews/review_*.md` unless the user names one. Load skills from the Section 3 table for the confirmed scope. The review **must** answer whether that scope is ready for public release (`Ready for public release` or `Blocked by {IDs}`). Leading criteria: `custom_instructions.md` when present, loaded skills, Section 4. Compact always-on distillate (security, races, docs, orphans). No second closer.
- C# UI tests live in `{App}.UiTest` (TUnit + `TUnit.Playwright`), not `{App}.E2E`. Playwright asserts named UI requirements, not smoke-only.
- Design apps and libraries so an agent can debug them (smallest command, filterable tests, traces).
- C# tests (unit, bUnit, Playwright UI) are TUnit only (`TUnit.Playwright` in `{App}.UiTest`). Playwright, web, Blazor, and test skills no longer duplicate journey/viewport/runner rules.
- Try* APIs surface failure as code, message, or type (`out` preferred; documented TLS last-error only when `out` cannot be added). Prefer auto-properties; explicit `volatile` fields; least visibility and least setter.
- Profile C# hot paths with `dotnet-trace` (Release only) when the user asks or the step is hot-path optimization. GC counts belong in that session, not production.
- Section 6 is the workflow router (load skill; `/implement` after plan approval). Stages stay in the skill.
- 100% exit-path coverage is a C# / TUnit gate (`tech-csharp.md`, `tech-tunit.md`), not an always-on rule.
- Trust-boundary limits (size, count, range, time, rate) must be agreed with the user; record constant vs configurable.
- `/requirements` records required behavior and expected properties (shall / shall not / shall exhibit). Tests in plans are `TEST-<AREA>-<TOPIC>`. Implementation stays in `/plan`. `/plan` links an existing requirements file; otherwise it runs requirements first.
- Plans lock implementation (`How` + Before/After) for a weaker executing agent, with first-class test **content** (`TEST-<AREA>-<TOPIC>` cards: scenarios, edges, constellations, contradictions, gaps), step experience, and public-API snippets. Class and Layer may be named. Test code in the plan is allowed; it does not replace Content. Extra tests at implement time are allowed.
- Plans **link** the requirements file (real Markdown path) and do not copy the requirement list. Tick `Met` in that file.
- Requirements are verified at step close (Done-when runs). IDs stay out of product code.
- Council runs in the same agent. No subagent advisors or peer-review round.
- Section 3 Tech Load maps `GlobalUsings.cs` to `tech-csharp.md` + `tech-solution.md`, `.editorconfig` to `tech-solution.md`, `global.json` to `tech-tunit.md`, and C# tests as `*Tests.cs` in `{Project}.Tests/` (not `*.Tests.cs`). C# copyright syntax lives in `tech-csharp.md` so it applies when only `.cs` files are in scope.
- `/commit-message` writes a specific message (named outcomes, before/after, examples), not a slogan. Updates `CHANGELOG.md` when the scope is a release.
- Briefings (not “review briefs”) are the post-implement packet (try-this, acceptance evidence, walkthrough, per-file Look at).
- Shared product web UI rules live in `tech-web.md` (phone-first layout, locked breakpoints, CSS/JS placement, a11y). Blazor keeps stack mechanics in `tech-blazor.md`. Playwright stays journeys and debug.
- Read and write files with stream/reader APIs. Do not slurp unbounded files into a single string or byte array.
- Performance is a feature: general rules in always-on instructions; GC, SIMD, and pools in the language skills. Gen-1 survival costs more than gen-0 on .NET hot paths. `ref struct` is a special-case stack tool, not a default.
- Dependencies need approval (what, why, license, alternatives). No shell/PowerShell/Python scripts in repo or chat except last resort with explanation.
- Test strategy lives in `tech-test.md`; TUnit, pytest, Rust, and Playwright skills hold runner mechanics only (no duplicated case-design rules). C# test methods are PascalCase without underscores (`PairEmptyRepoReturnsNone`).
- Warning suppressions always need user approval and a tech-skill template (rule id, reason, scope). Global C# `NoWarn` needs one comment per id, including why it is global (`tech-csharp.md`). `IDE1006` naming is EditorConfig-only (`tech-solution.md`); `NoWarn` does not clear the IDE squiggle.
- Non-temporary documents are English. Chat may follow the user.
- After writing a plan, walk it twice: requirements coverage and conversation coverage.

### Documentation

- `README.md` and `AGENTS.md` list the new workflows and tech skills.
- `tech-web.md` locks phone-first responsive layout (320px floor; 768 / 1024 / 1280 bands), CSS layers, and JS-vs-CSS rules. Playwright product journeys use those viewports.

---

## 1.0.0

### ExitPointGaps performance

- **Per-project parallelism** (default: all projects in scope concurrently); cap with `--max-parallelism <n>`
- **Solution pre-build** once before multi-project loops (skipped with `--no-build` or single project)
- **Streaming output:** aggregated `summary.json` is **schema v3** with `reportFile` indirection; per-project reports remain schema v1
- **Memory:** drop Roslyn `Compilation` after exit collection; scoped Cobertura parse; incremental per-project writes
- **Pipeline overlap:** Cobertura parse runs in parallel with Roslyn compile per project
- **Benchmark (CopilotAIWorkflow.slnx, Release, `--no-build`):** serial ~22.8s vs parallel ~12.0s (~47% faster)

### Breaking changes (aggregated JSON only)

| v2 | v3 |
|----|-----|
| `schemaVersion: 2` with embedded `report` objects | `schemaVersion: 3` with `projects[].reportFile` |
| Single-file multi-project `-o out.json` | Multi-project requires directory `-o reports/` or stdout `--stream` |

Migration: read `summary.json` for counts; load each `{reportFile}` for `exitGaps[]`.

### CLI

- `--max-parallelism <n>` — bounded concurrency (`n >= 1`)
- `--stream` / `--no-stream` — NDJSON stdout for multi-project runs without `-o`

### Rebrand (at this point)

- **ExitPointGaps** replaces `CoverageGap.Tool` + `CoverageGapAnalysis` (analysis integrated into tool assembly)
- **CSharpStyleChecker** replaces `CSharpStyleValidator`
- Version line restarts at 1.0.0 (not 3.0 continuation)
- CLI: `dotnet tool run exitpointgaps` (was `coveragegap`)
- Diagnostic IDs renamed **CSV001–CSV008** → **CSC001–CSC008** (`csc_max_line_length` editorconfig property)
- See migration table below

### Migration

| Old | New |
|-----|-----|
| `dotnet tool install CoverageGap.Tool` | `dotnet tool install ExitPointGaps` |
| `dotnet add package CoverageGapAnalysis` | use `ExitPointGaps` CLI (no library package) |
| `PackageReference CSharpStyleValidator` | `CSharpStyleChecker` |
| Analyzer rule IDs `CSV001–CSV008` | `CSC001–CSC008` |

---

> **Historical (pre-rebrand):** Entries below describe packages and names before 1.0.0.

## 2.1.2

### CSharpStyleValidator

- **CSV003:** Clarified exemptions — private members inside **private nested types**, **explicit interface implementations**, and **local functions** are no longer flagged; outer-type private members still require `_PascalCase`
- **CSV008:** Confirmed exempt when created type differs from contextual target (e.g. `IA a = new A()`, `IList<int> x = new List<int>()`); regression test added
- **CSV008:** Exempt array and collection initializers when the contextual target cannot use a collection expression (`Memory<T>`, `ReadOnlyMemory<T>`) or differs from the created type (e.g. `ReadOnlyMemory<byte> m = new byte[] { … }`)
- **CSV006:** Count `??` and `??=` as dual completion arms; multi-arm `?:`, `??`, `??=`, and `switch` exits share an operator group so line breaks cannot hide multiple completion paths
- **CSV007:** Plain `volatile` read/write allowed; forbid non-atomic `++`, `--`, and compound assignments (use `Interlocked`)

### Documentation

- Demo `CompliantExample` includes manual `IEnumerable<int>` with private nested enumerator
- `tech-csharp.md` documents CSV003 and CSV008 exemptions

## 2.1.0

### CSharpStyleValidator

- **CSV008:** Require target-typed `new()` and collection expressions `[]` instead of redundant explicit type names when the type is known from context (declaration, assignment, return, or argument)
- **Violations:** parameterless `new Type()`, empty object initializer `new Type() { }`, `new List<T>()`, collection initializer `new List<T> { … }`, array initializer `new T[] { … }`
- **Exemptions (unchanged behavior):**
  - Constructor calls with arguments: `new Foo(1)`
  - Object initializers with members: `new Foo() { Prop = value }`
  - Polymorphic construction: `Base b = new Derived()`
  - Interface or base-type targets: `IList<int> x = new List<int>()`
  - Generic type parameters: `T t = new T()`
  - `throw new ArgumentException()` and similar throw contexts
  - Rank-sized arrays without element initializer: `new int[n]`

### Documentation

- `tech-csharp.md` and `copilot-instructions.md` aligned with CSV008 exemptions and allocation guidance
- Demo sample: isolated CSV008 violation file; Csv005 no longer cross-triggers CSV008

## 2.0.0

### CoverageGap.Tool

- **Single-call gate:** `dotnet tool run coveragegap` / `… run` runs tests, collects Cobertura, and reports exit gaps
- **Zero-arg default:** from repo root, gates all production projects in the auto-discovered solution
- **Scoped targets:** `run project <csproj>...`, `run solution [path]`, `plan project <csproj>`
- **Parallel-safe:** unique `--work-dir` per invocation; relative `-o` under work dir; default stdout
- **Solution gate:** projects run sequentially; parallel per-project runs planned for a future release
- **Gate scope:** `run` gates class-library production projects; executable hosts (`OutputType` `Exe`) are excluded (including the tool itself)
- **Cancellation:** Ctrl+C and Unix SIGINT/SIGTERM cancel in-flight `dotnet` subprocesses
- **Isolated Cobertura:** results read only from the invocation work directory, not a global `TestResults/` scan

### Documentation

- README, `PACKAGE_README.md`, and `tech-tunit.md` document the CLI workflow

## 1.1.0

### CSharpStyleValidator

- Repo clone: auto-apply via root `Directory.Build.targets` for `netstandard2.0`+ and .NET Core App projects (including Roslyn source generators)
- NuGet: analyzers load from `analyzers/dotnet/cs` (bundled `ExitPoints.dll`); no MSBuild targets in the package
- Sample: `samples/CSharpStyleValidator.Demo/` — CSV* violations, source generator, packed NuGet verification

### Documentation

- README Quickstart with NuGet shields, consumer TFM matrix, and minimum SDK (Roslyn 4.14 / SDK 9.0.300+)
- `PACKAGE_README.md` requirements per package
- CoverageGap.Tool usage in `tech-tunit.md`
- Central package version in `Directory.Build.props` (`VersionPrefix`)

### Packaging

- Symbol package (`.snupkg`) for `CoverageGapAnalysis`

## 1.0.0

Initial public release.

### CSharpStyleValidator (NuGet)

Roslyn analyzer package enforcing CopilotAIWorkflow C# style as compiler errors:

| ID | Rule |
|----|------|
| CSV001 | Line length ≤ 160 (strings/comments masked) |
| CSV002 | No `var` |
| CSV003 | Private `_PascalCase` |
| CSV004 | No `.Result` / `.Wait()` on `Task` |
| CSV005 | `using` only in `GlobalUsings.cs` |
| CSV006 | At most one exit point per source line per callable |
| CSV007 | `volatile` fields: plain read/write allowed; non-atomic ops require `Interlocked` |

### CoverageGap.Tool (global tool)

- `coveragegap run` — test, collect Cobertura, and gate exit-point coverage
- `coveragegap plan` — export exit-point manifest without running tests

### CoverageGapAnalysis (library)

Cobertura parsing, branch-gap analysis, and exit-point comparison for agent-oriented coverage workflows.

### Agent workflow

- Exit-point coverage gate in `copilot-instructions.md` §4.5 and `tech-tunit.md`
- Blazor/Razor: exhaustive bUnit component tests per `tech-blazor.md`

### Requirements

- .NET SDK 10.0 (`global.json` pins 10.0.100)
- Target framework `net10.0` for applications in this repository; analyzer packages target `netstandard2.0` and apply to consumers from `netstandard2.0` / `net5.0`+
