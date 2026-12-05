# Decision — No time, private data, or decision history in written files

**Status:** accepted

**Context:** Agents wrote timestamps, relative times, person/machine names, and workflow decision history into files and commit messages although no skill requested them: dates in plans and reviews, remarks such as "owner feedback at Gate B" or "corrects the earlier answer" in requirements and domain pages, approver names in the port manifest template, and plan/slice paths in `reqtrace accept --allow-gap` reasons. ReqTrace fingerprints the requirement sentence and `Done when`, so stripping a date later forces `confirm` on every proving card.

**Decision:**
- No written file and no commit message holds a date, clock or relative time, weekday, or person, account, machine, or e-mail name; workflow files name actors by role. Allowed: dates the software handles (format examples, log samples, fixtures), measured durations, and the copyright year.
- Durable documents (`spec/`, `docs/`, READMEs, code comments) also hold no decision history: no gate, stage, or step names of the producing run, no plan, review, or card IDs, no "who asked" phrasing, and no appended corrections. They state the current fact or reason directly. A domain entry's `**Source:**` names who (by role) or what, never when.
- An `reqtrace accept --allow-gap` reason states a product fact (`"the export page is not built yet"`), never a plan, slice, gate, or card ID.
- Reviews rate every hit as an Error; `/evolve` Stage 5 strips stray history from touched `spec/` and `docs/`; `/commit-message` enforces the same ban.

**Rejected:**
- Allowing dates in git-ignored workflow files only — workflow files feed durable documents by copy, and git already answers when and who.
- Rating decision history as Cosmetic outside active requirement sentences — leaves internal workflow chatter in released domain pages and complicates review severity.

**Consequences:** "When" and "who" questions go to `git log`. Cleaning legacy history from an active requirement sentence or `Done when` changes its ReqTrace fingerprint, so an independent reviewer confirms affected cards.

**Enforced in:** [`copilot-instructions.md`](../../.github/copilot-instructions.md) §4.6 and §4.7; [`tech-docs.md`](../../.github/skills/tech-docs.md) § No history, § Sync check, § Review severity; [`tech-spec.md`](../../.github/skills/tech-spec.md); [`tech-docs-templates.md`](../../.github/skills/tech-docs-templates.md); [`tech-reqtrace.md`](../../.github/skills/tech-reqtrace.md) § Accept; [`tech-reporting.md`](../../.github/skills/tech-reporting.md) § Decision card; [`workflow-review.md`](../../.github/skills/workflow-review.md) `Repo` and `Docs project` hunts; [`workflow-requirements.md`](../../.github/skills/workflow-requirements.md); [`workflow-evolve.md`](../../.github/skills/workflow-evolve.md); [`workflow-plan.md`](../../.github/skills/workflow-plan.md); [`workflow-commit-message.md`](../../.github/skills/workflow-commit-message.md); [`workflow-port-dotnet-rust-books.md`](../../.github/skills/workflow-port-dotnet-rust-books.md).
