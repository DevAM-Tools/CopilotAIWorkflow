# Decision — `/evolve` builds faster after Gate A without weaker checks

**Status:** accepted

**Context:** `/evolve` gave good results but was slow and expensive after Gate A. Evidence from this repository:

- One plan held 133 KB, its Step 1 `How` 44 KB with about 1,000 lines of C#; the Builder and every review read the
  whole plan, about 1.3 MB of reading for one slice.
- Six step reviews of one run found 0 findings. A Closing Review said Ready; a fresh review the next day found 6
  Errors, one of them a formatter splitting `?.`.
- Build, filtered tests, and the formatter take seconds here (Release build 2–4 s, 219 tests 12 s, formatter 2 s).
  Builder time goes into model turns: wide reading, many small edits, solution builds, loops on one error. The only
  long subagent run in the logs needed 150 `Edit` calls and 15 solution builds.
- A session ended after every slice when the context window was unknown or at most 200k tokens.
- Each progress note listed every slice; a plan step's status sat in three places; a second full briefing was
  written per batch.

The maintainer set the bounds: requirements stay precise and are not shortened; plans stay detailed enough that a
weaker Builder cannot build them wrong; instructions and templates stay; trace bookkeeping stays.

**Decision:**

- Subagents are optional, never required. Where the tool starts one reliably, the Closing Review and its re-reviews
  run in one fresh-context subagent on the model of the session that runs `/implement` or the strongest available,
  and a Full, Spec, or Exam council in one on the strongest available; Lite councils, a Lite Exam included, and the
  Sweep stay in the session; never one subagent per council view. Without one, the session runs it.
- Each plan step (including `/evolve` size M and L — never skipped) gets a step check (mini review of all new and modified files in the step's diff plus callers and touched earlier steps); the full review runs
  once, as the Closing Review. The Closing Review reuses the final test run when only `reviews/` changed, and a
  re-review covers only fixes and what they touch. Rules a build analyzer enforces are proven by the build.
- A Builder reads the shared plan sections and its own step; every step stands alone.
- A handoff holds at most ~5 production files and ~600 production lines; one Builder serves a slice where the tool
  can continue it; the brief names reads, edit form, commands, a self-check, and the stop rule; the report counts
  builds and test runs.
- `/evolve` continues across slices in one session until Gate B; a summarized context resumes from `evolve/state.md` ([public-repo-hygiene](public-repo-hygiene.md));
  on a tool that neither summarizes nor reports its context, the Lead rereads the skill and the state at each slice
  start.
- The progress note is a three-line quote block that starts with `▶` and says what is left.
- A plan step's status lives in the Step Overview; `reqtrace check` runs when a step or stage closes; Gate B over
  several slices shows a batch head that links the slice briefings; a touched dream reuses the Closing Review's docs
  results.

**Rejected:**

- One subagent per council view: five readers of the same inputs, and the Skeptic-first order is lost.
- Every review and council in the session that wrote the work: the evidence above shows what it misses.
- Compact plan forms now (example tables, the Lead writing the critical core into the files): untested; a trial on a
  real slice comes first.
- `Run: all` as the only way to keep going: it also drops the batch size of three slices.
- A full write guard that also times every file under the workflow folders before each handoff, review, and council:
  it costs a listing per handoff and about 1 KB of rule text; the maintainer chose the simple guard.
- A snapshot copy of the files in scope before each handoff: a real undo, but a new command pattern per handoff.
- Shorter requirements or instructions: the maintainer rejected both; the cost sits in repeated reading and writing.

**Consequences:** A slice reads and writes less, waits less for the person, and gets one independent full review. A
fresh-context review needs a brief, and the Lead waits while it runs. The step check leaves Repo, Outsider, UI
parity beyond the pages a step builds, Performance off the hot paths, and the Trace **Meaning** hunt to the Closing
Review, so the Closing Review is never skipped for size L. Watch
the build count in Builder reports and tune the handoff size from it. The write guard after a subagent returns
compares the start lists (`copilot-instructions.md` §4.14) and undoes only tracked text files from `HEAD`; a file the run
created, a binary file, or a file under a git-ignored workflow folder is reported, never deleted. Residual risk: an edit under
`plans/`, `reviews/`, `councils/`, or `evolve/` is not seen; the brief's **Never** line and the Closing Review guard it.

**Enforced in:** [`copilot-instructions.md`](../../.github/copilot-instructions.md) §4.14, §5, §5.1;
[`workflow-review.md`](../../.github/skills/workflow-review.md) § Fresh context, § Step check, § Modes;
[`workflow-council.md`](../../.github/skills/workflow-council.md) § Fresh context;
[`workflow-implement.md`](../../.github/skills/workflow-implement.md) Stage 1, Stage 2 item 10, Stage 5;
[`workflow-evolve.md`](../../.github/skills/workflow-evolve.md) § Builder, Stage 3, § Context;
[`workflow-plan-templates.md`](../../.github/skills/workflow-plan-templates.md) § Shared Block;
[`tech-docs.md`](../../.github/skills/tech-docs.md) § Reading tiers;
[`tech-reporting.md`](../../.github/skills/tech-reporting.md) § Progress note, § Batch head;
[`tech-reqtrace.md`](../../.github/skills/tech-reqtrace.md) § When to run what;
[`workflow-dream.md`](../../.github/skills/workflow-dream.md) § Modes.

**Size:** After compaction and deduplication, `tech-reporting.md`, `workflow-review.md`, and `tech-reqtrace.md` are within `tech-instructions.md` § Size budgets; `workflow-evolve.md` carries a documented exception in [requirements-driven-loop](requirements-driven-loop.md).
