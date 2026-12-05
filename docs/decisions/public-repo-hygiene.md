# Decision — Separate ephemeral `/evolve` state from git-tracked `spec/` and enforce public-repo hygiene

**Status:** accepted

**Context:** Preparing a public repository built with `/evolve` exposed three leaks in the workflow kit:
- `spec/state.md` (loop position, `Gates:`, `Builder:` model string, `Queue`, `Batch`, `Last dream`) and `spec/open.md` (interactive `Q-*` decision cards) lived inside git-tracked `spec/`. They changed on every plan step, leaked internal AI tooling and model names into commits, and caused agents to link public ADRs (`docs/decisions/*.md`) and requirements (`spec/requirements/*.md`) to `spec/open.md` and `Q-*` IDs.
- Public docs (`README.md`, ADRs) could pick up local workstation paths (`/mnt/...`, `C:\Users\...`), local WSL distro names, local-machine assumptions, or leftover source-language symbols when porting/rebuilding.
- Consumer repositories lacked one canonical `.gitignore` checklist separating always-ignored workflow folders from optional local-only entries for public clean-room repos.

Verification of [`SnapshotReader`](../../src/ReqTrace/Reading/SnapshotReader.cs) and [`RepositoryLocator`](../../src/ReqTrace/Cli/RepositoryLocator.cs) confirmed that `reqtrace` reads only `spec/index.md`, `spec/requirements/*.md`, `spec/tests/*.md`, `spec/trace.ignore`, `spec/trace.lock`, and source markers — never `state.md` or `open.md`.

**Decision:**
- Move `/evolve` ephemeral state to a dedicated git-ignored folder `evolve/` (`evolve/state.md`, `evolve/open.md`) alongside `plans/`, `reviews/`, `councils/`, `illustrations/`, and `docs-repair/`. Keep `spec/` 100% pure product truth (`spec/index.md`, `spec/requirements/`, `spec/tests/`, plus `spec/trace.lock` and `spec/trace.ignore` when tracked).
- Forbid citing `plans/`, `reviews/`, `councils/`, `illustrations/`, `docs-repair/`, `evolve/`, `state.md`, `open.md`, or `Q-*` decision card IDs from any public product document (`README.md`, `docs/**`, `spec/**`; exempt workflow-kit files and kit docs describing the kit in a kit repo). Answered decision cards land their rationale and outcome directly in `docs/decisions/<slug>.md` (ADR) and/or `spec/`, and are then removed from `evolve/open.md`.
- Add a public-repo hygiene check to [`tech-docs.md`](../../.github/skills/tech-docs.md) § Sync check and [`workflow-review.md`](../../.github/skills/workflow-review.md) (`Repo` and `Docs project` hunts) covering workstation leaks, ephemeral workflow files/markers, and target-language hygiene in `docs/reference/` and `docs/concepts.md` when porting/rebuilding.
- Publish one canonical `.gitignore` contract in [`tech-docs-templates.md`](../../.github/skills/tech-docs-templates.md) § `.gitignore` distinguishing always-ignored ephemeral artifacts from optional clean-room local-only entries, linked from [`README.md`](../../README.md) § Adopting.

**Rejected:**
- Hidden `.evolve/` directory — keeps `spec/` pure, but breaks the visible top-level folder convention of `plans/`, `reviews/`, `councils/`, `illustrations/`, and `docs-repair/`, and hides `open.md` from operators answering cards in default file listings.
- Keeping `spec/state.md` and `spec/open.md` inside `spec/` as git-ignored files — leaves `spec/` mixed tracked/ignored, makes accidental `git add spec/` leaks likely if `.gitignore` is incomplete, and preserves the false association between `spec/` and `open.md`.

**Consequences:** `spec/` holds only durable product truth, `.gitignore` needs one `/evolve/` line, and `reqtrace` requires no code changes. Existing in-flight `/evolve` runs with legacy `spec/state.md` or `spec/open.md` copy them into `evolve/` on Stage 0 resume and instruct the user to remove the legacy files from git.

**Enforced in:** [`copilot-instructions.md`](../../.github/copilot-instructions.md) §5.1, [`tech-spec.md`](../../.github/skills/tech-spec.md) § Layout, [`tech-docs.md`](../../.github/skills/tech-docs.md) § Doc set & § Sync check, [`tech-docs-templates.md`](../../.github/skills/tech-docs-templates.md) § `.gitignore`, [`tech-reporting.md`](../../.github/skills/tech-reporting.md) § Decision card, [`workflow-evolve.md`](../../.github/skills/workflow-evolve.md) Stage 0 & Release Gate, [`workflow-review.md`](../../.github/skills/workflow-review.md) § Property hunts & § Docs.
