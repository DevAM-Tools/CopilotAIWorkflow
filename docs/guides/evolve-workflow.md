# Evolve Workflow Guide

`/evolve` turns feature requests into verified, documented, and traceable code across multiple feature packets in one repository. You stay in control at four speaking stops while the agent handles specification, planning, tests-first implementation, verification, and review.

![Evolve packet lifecycle and four speaking human stops](../images/evolve-flow.svg)
Mirrors: [`.github/skills/workflow-evolve.md`](../../.github/skills/workflow-evolve.md)

## Four speaking stops

| Stop | When it happens | What you review | Your reply |
|------|-----------------|-----------------|------------|
| **Spec Gate** | After drafting requirements and test cards for a feature packet | Plain-language, slice-grouped Spec delta (`evolve/<packet>/delta.md`) plus unedited `reqtrace report` | `approve` (records as `planned`), `change …`, `hold`, or `reject` |
| **Decision Gate** | Only when a decision card or blocker leaves no selectable slice | Full decision card(s) with problem, options, and consequences (`evolve/open.md`) | Answer in your own words or pick an option |
| **Release Gate** | After a slice batch or full packet is built, tested, and reviewed | Plain-language Briefing (`evolve/<packet>/briefing*.md`) with **Try this**, **Attention**, **Discovered / proposed requirements**, and `reqtrace report` | `accept`, `include` / `omit` discovered items, or `change …` |
| **Commit Stop** | Right after Release Gate `accept` and clean-state checks pass | `evolve/<packet>/commit_message.md` and exact `commit_paths.txt` | Commit in git, then reply `committed <packet>` |

## Everyday commands

| You type | What happens |
|----------|--------------|
| `/evolve` (or `/evolve resume`) | Resume the active packet at its saved position in `evolve/state.md` |
| `/evolve <packet>` | Switch to or start a named feature packet |
| `/evolve status` | Print a read-only one-screen overview of all packets, open cards, holds, and `reqtrace` counts |
| `/evolve all` | Build every selectable slice of the active packet in one run until Release Gate |
| `lift hold <packet>` | Resume a parked packet from `on-hold (<prior-status>)` |
| `committed <packet>` | Mark an accepted packet committed and clean up `evolve/<packet>/` |
| `reqtrace status --open` | Show overall and per-area requirement progress plus every open/to-do item (`--json` for agents) |

## Working on multiple features safely

- **Specify now, build later:** Approving a packet at **Spec Gate** records its requirements in `spec/trace.lock` with proof state `planned`. Unstarted slices do not break `reqtrace check` while you build a different packet first. Only when a slice starts building does `/evolve` run `reqtrace due --only <slice IDs>` to enforce tests and proof for that slice.
- **Dictate mid-build without chaos:** Sending a new feature request while a slice or another session is active saves it verbatim into `evolve/inbox/<slug>.md` without touching `spec/` or the active build. Intake runs at the next slice boundary.
- **Parallel agents on two features:** One working copy allows at most one `spec/`-editing session at a time (`Session:` guard in `evolve/state.md`). To build Feature A and Feature B in parallel, create a separate `git worktree` per branch — each worktree gets its own `dotnet tool restore` and git-ignored `evolve/` folder, and each packet accepts only its own IDs via `reqtrace accept --only @evolve/<packet>/ids.txt`.
- **Discovered behavior during implementation:** If building a slice creates useful user-visible behavior not covered by an existing requirement, the agent never silently rewrites `spec/`. Instead, it lists a ready `proposed` requirement under **Discovered / proposed requirements** in the Briefing so you decide `include` or `omit` at **Release Gate**.

## What belongs in git vs. stays local

| Location | Git-tracked? | Purpose |
|----------|--------------|---------|
| `spec/requirements/`, `spec/tests/`, `spec/index.md` | Yes | Durable product truth and test cards |
| `spec/trace.lock`, `spec/trace.ignore` | Yes (optional in clean-room public repos) | Accepted baseline (`planned` / `due` proof states) |
| `docs/` (`architecture.md`, `domain/`, `decisions/`, `guides/`) | Yes | Durable documentation without dates or workflow history |
| `evolve/` (`state.md`, `open.md`, `inbox/`, `handoffs/`, `<packet>/`) | **No** (`.gitignore`) | Local working state, drafts, plans, reviews, briefings, and commit drafts |

Full rules and safety stops: [`.github/skills/workflow-evolve.md`](../../.github/skills/workflow-evolve.md) · Rationale: [`docs/decisions/evolve-packets-and-gates.md`](../decisions/evolve-packets-and-gates.md).
