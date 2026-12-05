# Evolve Workflow

Load on `/evolve`, `/evolve <packet>`, `/evolve status`, `/evolve all`, or dictated build requests. Apply `copilot-instructions.md`. Load now: `tech-spec.md`, `tech-reqtrace.md`, `tech-reporting.md`, `tech-docs.md`. Read `workflow-evolve-templates.md` when updating `evolve/state.md`, printing `/evolve status`, writing `evolve/inbox/` or `evolve/handoffs/`, launching Builder, or hitting a safety stop.

**Purpose:** Continuously build one product across multiple feature packets from requirements on any stack. Person acts only at speaking gates; agent specifies, plans, builds, tests, verifies, reviews, and documents.

## Gates and stops

| Stop | When | Person sees | Budget |
|------|------|-------------|--------|
| **Spec Gate** | After Spec delta | Plain-language, slice-grouped Spec delta (`evolve/<packet>/delta.md`) | `tech-reporting.md` |
| **Decision Gate** | Waiting cards or blocker, no selectable slice | Full decision cards (`evolve/open.md`) | Batched when nothing selectable remains, or at next gate |
| **Release Gate** | After built packet/batch | Plain-language Briefing (`evolve/<packet>/briefing*.md`) | `tech-reporting.md` |
| **Commit Stop** | Right after Release Gate accept | Clean-state checks, `evolve/<packet>/commit_message.md`, `commit_paths.txt` | Stops until person replies `committed [<packet>]` |

Stop at no other gate (except § Safety stops). Print a progress note after each step (§ Progress note; never ask/wait). Plans and findings are agent handoffs; show only on request. Projects may add `plan` to `evolve/state.md` `Gates:`.

**Flow:** `0 Resume → 1 Intake → 2 Spec delta → Spec Gate (change → 2; approve → planned / 3) → 3 Select slice (slice planned → due) → 4 Build (2 failed remedies → card + 3) → 5 Close slice (batch open → 3; batch full/queue empty → Release Gate: change → 1, accept → Commit Stop → committed [<packet>]).`

## Commands

| Invocation | Action |
|------------|--------|
| `/evolve status` | Read-only one-screen overview (§ Status view). Edit nothing |
| `/evolve <packet>` | Work on `<packet>` (respects § Safety stops) |
| `/evolve` / `/evolve resume` | Resume **Position** in `evolve/state.md` |
| `/evolve all` | Build every selectable slice of active packet in one run (§ Run all) |
| `lift hold <packet>` / `resume <packet>` | Restore `<packet>` from `on-hold (<prior-status>)` to `<prior-status>` |
| `committed [<packet>]` | Mark accepted packet committed (name `<packet>` when >1 packet is `accepted`) |
| Dictated request | Intake into new/named packet, or drop into `evolve/inbox/<slug>.md` if another session/slice is active |

## Packets and state

Ephemeral state lives under git-ignored `evolve/` (`tech-spec.md` § Layout; never create top-level `plans/`, `reviews/`, `councils/` piles):
- `evolve/state.md`: `Session` (opaque role slug, e.g. `lead-profiles`, never dates/usernames/machine names per `tech-docs.md` § No history), `Position` (`<packet> · <slice> · <stage>`), `Gates`, `Builder`, `Run`, **Packet table** (`Packet | Status | Cards | Depends on | Note`), and active `building` packet **Queue** & **Batch** (`workflow-evolve-templates.md` § State). Keep `committed` rows in the table until pruned by the person.
- `evolve/open.md`: waiting decision cards (`tech-reporting.md` § Decision card, each with `Packet: <packet>`).
- `evolve/inbox/<slug>.md`: drop-folder (one unique file per dictation or incoming cross-repo handoff; never overwrite an existing file).
- `evolve/handoffs/<packet>_to_<target>.md`: outgoing cross-repo handoffs (kept outside `evolve/<packet>/` so deleting the packet folder on `committed` never destroys a handoff).
- `evolve/<packet>/`: `ids.txt` (one packet REQ/TEST ID per line for `reqtrace --only @evolve/<packet>/ids.txt`), `queue.md` (per-packet slice queue so approving another `planned` packet never overwrites the `building` packet's queue), `delta.md`, `plans/`, `councils/`, `reviews/`, `briefing*.md`, `commit_message.md`, `commit_paths.txt`. Delete `evolve/<packet>/` ONLY when **all** slices of `<packet>` are `committed` and durable knowledge sits in `spec/` and `docs/`.

Closed packet statuses: `inbox` · `draft` · `gate-spec` · `planned` (approved via `accept --only @... --planned`) · `building` (at most **one** per working copy) · `built` (all slices `✅`) · `gate-release` · `accepted` (clean-state green, waiting at Commit Stop) · `committed` (all slices committed; `evolve/<packet>/` deleted) · `on-hold (<prior-status>)` (parked with reason in `Note`; skipped by selection and `Run: all`; only person lifts via `lift hold <packet>`, restoring `<prior-status>`) · `dropped`. Parking a `building` packet with unfinished `due` slices requires person agreement and reverting those unfinished slices via `reqtrace accept --only <unfinished-slice-IDs> --planned` so repo-wide `reqtrace check` stays green.

**Queue** (`evolve/<packet>/queue.md`, mirrored in `evolve/state.md` for the active `building` packet) holds one line per slice (`status — name — REQ & TEST IDs — depends on — blocked by`; `⬜` · `🚧` · `✅` · `⚠️`). ❗ Keep `✅` lines until their batch commits.

## Status view

Read-only `/evolve status` (edit zero files; `workflow-evolve-templates.md` § Status view):
1. Read `evolve/state.md`, `evolve/open.md`, `evolve/inbox/*.md`, `evolve/handoffs/*.md`, and (read-only) any foreign `<repo-path>/evolve/state.md` in `Depends on`.
2. Run `reqtrace report --only @evolve/<packet>/ids.txt` per packet with an ID file (reads exact `errors` and `open gaps` counts).
3. Print one screen: packet table (status, holds + reasons, resolved foreign deps), every uncommitted `accepted` packet (linking its `evolve/<packet>/commit_message.md` and `commit_paths.txt`), open cards by packet & title (flagging provisional ones), queued `evolve/inbox/` files, pending `evolve/handoffs/`, and the ReqTrace summary per packet.

## Safety stops

Stop wherever work would otherwise pile up unseen (filled examples + progress-note lines: `workflow-evolve-templates.md` § Safety stops):
1. **Session guard:** set `Session: <opaque-role-slug>` on start and clear `Session: none` at stop/exit **only when this session acquired it** (never touch `Session:` on `/evolve status`, parallel-dictation `idle`, or `session-conflict`). A second session finding `Session` ≠ `none`:
   - If the caller only dictated a new feature/request → write one unique drop-file `evolve/inbox/<slug>.md` (exempt from `session-conflict`; touches neither `spec/` nor `evolve/state.md`), print the saved path and *"Queued for intake at next slice boundary; active session untouched"*, and exit (`idle`).
   - Otherwise → stop immediately and ask before editing `spec/` or `evolve/` (`session-conflict`).
2. **Commit Stop:** Release Gate accept runs clean-state checks (Release build, lint, full tests + TRX on .NET, `reqtrace check --only @evolve/<packet>/ids.txt` plus full `reqtrace check` verifying 0 errors), runs scoped `reqtrace accept` (for a mid-packet batch where `⬜` slices remain: `--only <built slice REQ & TEST IDs>` so unstarted slices stay `planned`; for the final commit where all slices are `✅`: `--only @evolve/<packet>/ids.txt`; skipped for Size-S fixes touching no `spec/` entry), writes `evolve/<packet>/commit_message.md` (mirroring to root `commit_message.md` only when this is the sole packet awaiting commit; `workflow-commit-message.md` skips changelog Grill Me unless releasing), saves exact commit paths in `evolve/<packet>/commit_paths.txt` (noting to partial-stage only this packet's `spec/trace.lock` hunks or commit `spec/trace.lock` last when multiple packets await commit), clears `Session: none`, prints the Commit Stop progress note, and stops with *"Commit now, then reply `committed <packet>`."* If all slices of `<packet>` are `✅`, set status `accepted`; if mid-packet `⬜` slices remain, keep status `building` (batch commit) and keep `evolve/<packet>/` intact.
3. **Uncommitted-packet guard:** never start a new slice of another packet while any packet has status `accepted` (not `committed`), unless the person explicitly overrides (rework slices finishing the active `building` packet are exempt).
4. **Provisional decisions:** code may proceed provisionally ONLY on reversible, non-security, non-dependency, non-architecture-break, non-host-effect choices (hard §4 gates MUST block the slice). Set `Built with: <option> (provisional)` on the card (`Packet: <packet>`). Release Gate cannot accept while any provisional card for that packet waits; a different answer transitions `gate-release → building`, queues a rework slice, and runs Spec Gate + independent `C3` confirmation if the answer changed a requirement.
5. **Inbox during build:** input arriving while a slice is `🚧` drops verbatim into a new `evolve/inbox/<slug>.md` file (print inbox progress note). Intake runs at the next slice boundary; never re-plan the running slice unless asked to switch.
6. **Packet size bound:** split a Spec delta above ~15 requirements into slice-anchored packets at intake.
7. **Closing Review budget:** cap Closing Review at **2 iterations** per slice; remaining findings go to the person (Decision Gate / Release Gate).

## Cross-repo dependencies

- `Depends on` may name `<repository path>#<packet>` (`<repository path>` relative to this repository's root, or absolute).
- Stage 0 reads `<repository path>/evolve/state.md` **strictly read-only** (never edit outside workspace; §1). If the foreign `state.md` is missing, unreadable, or lacks `<packet>` (fresh clone, worktree, or sandbox), stop (`waiting`), name the missing path, and ask the person to confirm status or override.
- A packet whose foreign dependency is not `committed` cannot be selected; progress note names the foreign packet and its status.
- Write outgoing handoffs to `evolve/handoffs/<packet>_to_<target>.md` in inbox-file format at Commit Stop, and mark ready for delivery on `committed <packet>` (person copies into `<target>/evolve/inbox/<slug>.md`, or agent writes a drop-file there only after explicit §1 permission).

## Stage 0 — Resume

- `/evolve status` → § Status view and exit (do not touch `Session`).
- Read `evolve/state.md` and `evolve/open.md` (copy legacy `spec/state.md`/`spec/open.md` into `evolve/` and add git removal to **Needs you**; create `spec/` per `tech-spec.md` if missing).
- Apply **Session guard** (including parallel dictation drop-file rule); once clear, set `Session: <opaque-role-slug>`.
- Resolve `reqtrace` call form (`tech-reqtrace.md` § Call form; ≥ `0.3.0`); if unmatched, request install in next Spec delta.
- Handle `lift hold <packet>` / `resume <packet>`: restore `<prior-status>` from `on-hold (<prior-status>)` and clear hold note.
- Handle `committed [<packet>]`: if >1 packet awaits commit (`accepted` or mid-packet Commit Stop) and `<packet>` was omitted, ask which packet was committed (listing every awaiting packet) and stop. Verify every path in `evolve/<packet>/commit_paths.txt` is clean in git (`spec/trace.lock` may remain dirty only from other uncommitted packets). If all slices of `<packet>` were `✅`: mark `<packet>` `committed`, delete `evolve/<packet>/` once durable knowledge sits in `spec/` and `docs/`, keep any `evolve/handoffs/<packet>_*` file, and clear `Queue`/`Batch`/`Run: slice` ONLY if `<packet>` owns `Queue`. If mid-packet batch commit: remove only committed `✅` lines from `evolve/<packet>/queue.md` and reset `Batch`.
- Apply answered cards (`tech-reporting.md` § Decision card) without history (`tech-docs.md` § No history); if an answered provisional card chose a different option, transition `gate-release → building` and queue a rework slice (running Spec Gate + independent `C3` confirmation if requirements changed); else re-queue unblocked slices.
- Resolve foreign `Depends on` read-only; enforce **Uncommitted-packet guard** before starting any slice.
- Read **Builder** (if unset, use request model or ask in next Spec delta; until set, Lead builds) and `Run` (default `slice`). Select `/evolve <packet>` or resume **Position** (skipping `on-hold` and blocked deps); print progress note before first edit.

## Stage 1 — Intake

- New dictation while a slice is `🚧` → write verbatim drop-file `evolve/inbox/<slug>.md` and continue running slice unless asked to switch.
- Read all input (including queued `evolve/inbox/*.md` at slice boundary, kept requirement files outside `spec/`, or a recovered port area); delete processed inbox drop-files once captured in `evolve/state.md`.
- **Recovered port area:** when a recovered area passes alignment/recovery and enters `/evolve`, create its packet in `evolve/state.md`; port/recovery status books (`port/STATUS.md` and any project recovery ledgers) link to the packet and hold no build status of their own.
- **Kept requirements:** diff external requirement files against current `spec/` in Stage 2 and strip all dates, times, names, and decision history (`tech-docs.md` § No history).
- Sort every statement: Obligation → Requirement (split above ~15 into slice-anchored packets) · Test idea/edge → Test card · Domain fact → `docs/domain/` now (no dates/history) · Structure → Spec delta **Architecture** · Build preference → `Builder`/`Run: all`/propose rule/plan constraint · Open fork → §4.16 (decide Detail/plumbing/Assumption; card Decision with `Packet:`).

Pick smallest size that fits (uncertain S fails S):

| Size | Fits when | Route in Stage 4 |
|------|-----------|------------------|
| S | ≤ 3 prod files; no public API, format, security, or architecture change | No plan. Failing test, fix, code tests, Sync check, Done-when proof, `/review` to 0 Errors / 0 High Perf |
| M | One slice | Plan (1 step), per-step **Step check** (`workflow-review.md`), Closing Review (≤ 2 iters) |
| L | Several slices | Plan per slice, per-step **Step check**, Closing Review (≤ 2 iters) |

## Stage 2 — Spec delta

- Run `workflow-requirements.md` (Delta mode; strip history per `tech-docs.md` § No history). Write test cards (`tech-spec.md`): ≥ 1 per new requirement and applicable class (`tech-test.md`). Read `tech-test.md` § Host safety now; put Visible/Global/Heavy cards in **Host effects** and keep Contained alternative until Spec Gate answers.
- Write/update `evolve/<packet>/ids.txt` (one packet REQ/TEST ID per line; keep it updated whenever Stage 2 `Change`, Stage 4 `/plan`, Release Gate `include`, or rework slices add/retire IDs).
- **Architecture:** read `tech-docs-templates.md` § `docs/architecture.md` now. Assign owning components and fill **Architecture** (Overview + `delta_components.svg` if new/changed; choices + rejected options; or `unchanged` + owners).
- **Council:** ❗ read `workflow-council.md` now and run Spec mode (`evolve/<packet>/councils/council_<packet>-spec.md`). Apply every gap: `add`/`fix` (edit + update `ids.txt` + `reqtrace check --only @evolve/<packet>/ids.txt` once) · `ask` (`evolve/open.md` card with `Packet:`) · `out` (proposed exclusion).
- Write `evolve/<packet>/delta.md` (`tech-reporting.md` § Spec delta: plain-language **What this is about**, top **What you need to judge**, slice-grouped requirements, >8-req chunked review offer, **What happens next**, unedited `reqtrace report --only @evolve/<packet>/ids.txt`). Never reach Spec Gate without **Council**. S-size fixes changing no obligation skip Stage 2 and Spec Gate.

## Spec Gate

Show `evolve/<packet>/delta.md` in chat (or walk slice-by-slice if >8 reqs and requested), set `gate-spec`, clear `Session: none`, stop (`gate`).
- **Approve:** set entries `active`; run `tech-reqtrace.md` § Setup 4–8 if install approved; if `spec/trace.lock` does not exist yet run unscoped `reqtrace accept --planned`, else run `reqtrace accept --only @evolve/<packet>/ids.txt --planned`; set packet `planned`, write **Builder**, cut slices into `evolve/<packet>/queue.md` (never overwriting another `building` packet's queue in `evolve/state.md`), print progress note. If user asked to specify/park only, stop (`idle`); else Stage 3.
- **Change:** patch; update `ids.txt`; re-run Spec council (`_<n>`) if requirement, scope, or **Architecture** changed; show changes and stop.
- **Hold / Reject:** set `on-hold (gate-spec)` (reason in `Note`) or `dropped` (discard proposed entries), clear `Session: none`, stop.
- Approve only on explicit words (`tech-reqtrace.md` § Accept); approval covers requirements, slices, public API, agent surface, limits, deps, host effects, and **Architecture**.

## Stage 3 — Select slice

- Enforce **Uncommitted-packet guard**, holds, and **Cross-repo dependencies** (never pick `on-hold` or uncommitted foreign dep).
- Load `evolve/<packet>/queue.md` into active `evolve/state.md` **Queue** and set packet `building`. Pick first selectable slice (rework slice → re-queued → `Position` → next unblocked `⬜`), mark `🚧`, update **Position**.
- **Per-slice `planned → due`:** before building that slice, run `reqtrace due --only <slice REQ & TEST IDs>` (`tech-reqtrace.md` § Proof states), leaving unstarted later slices `planned` so `reqtrace check` stays green at slice close.
- ❗ Continue immediately with the next selectable slice in the same session until Release Gate is due (Stage 5 / § Run all).
- None selectable → show open cards in full (**Decision Gate**), clear `Session: none`, run report (`waiting`).

## Stage 4 — Build

Load slice tech skills (§3). Store plans, reviews, and briefings in `evolve/<packet>/`.
1. **Size S:** failing test, fix, code tests + ledger, Sync check, prove Done-whens and tick `Met`, `/review` to 0 Errors / 0 High Perf → Stage 5.
2. **Plan:** run `workflow-plan.md` (Autonomous; `evolve/<packet>/plans/plans_<slice>.md`; append any newly created active card IDs to `evolve/<packet>/ids.txt` and `evolve/<packet>/queue.md` — new `active` cards already enforce `L6` without calling `reqtrace due`). Set **Position** to `Step 1 of {total}`. Approved **Architecture** binds (unapproved component/dep = Decision card).
3. **Card tests first:** Builder writes when set (§ Builder); Lead verifies vs card. Convert slice cards to marked tests and run. ❗ Verify every new test fails for the expected reason before code exists. Run `reqtrace check --only @evolve/<packet>/ids.txt` → 0 L6 for this slice's cards. Print progress note.
4. **Implement & prove:** run `workflow-implement.md` (Lead runs `workflow-review.md` § Step check after **every** step, Size M and L; Closing Review capped at **2 iterations**/slice — remaining findings go to person). Prove Done-whens through real boundary and tick `Met` before Stage 3 TRX check (`--only @evolve/<packet>/ids.txt`), Briefing (`evolve/<packet>/briefing_<slice>.md`), and Closing Review.
5. **Discovered behavior:** if implementing a slice builds useful user-visible behavior not covered by an existing requirement, never alter `spec/` silently — record a ready `proposed` requirement (obligation + Done-when) under **Discovered / proposed requirements** in `evolve/<packet>/briefing_<slice>.md` (and batch head) so the person can accept or omit it at Release Gate.

Two failed remedies of one root cause (§4.15) → card (`Packet:`), mark slice `⚠️` with `blocked by`, progress note, next slice. Never edit an `active` requirement to make it pass. Provisional builds follow § Safety stops item 4.

## Builder

Lead = `/evolve` session (strongest model); **Builder** = cheaper-model subagent executing locked plan steps (`workflow-evolve-templates.md` § Builder brief).
- **When:** Size M/L, tool supports cheaper subagent, **Builder** ≠ `none` (else Lead builds; log once). Never use Builder for plans, test cards, step checks, or gates.
- **Choose once:** use request model or ask in first Spec delta; Spec Gate saves exact string (never invent).
- **Handoff:** one Builder, one handoff at a time; record **start lists** (§4.14); cap ~5 prod files / ~600 prod lines (split `{n}a`, `{n}b`); reuse per slice where supported. ❗ Builder never runs broader than brief and never touches `spec/**`, `evolve/**`, or git writes.
- **Verify every handoff (never trust report):** (1) diff vs start lists → disallowed path triggers **Undo** + fail; (2) marked tests vs card Content + expected red-run; (3) Code tests ledger + host safety; (4) `Docs` + Sync check; (5) run `Verify` yourself (log silent model fallback); (6) record domain facts, print progress note. Failed handoff: sharpen `How`, retry once; second failure → Lead builds step.

## Stage 5 — Close slice

Sort new lines in `docs/domain/inbox.md` into `docs/domain/` topic pages (split pages over ~200 lines) and strip any stray time or decision history from touched `spec/` and `docs/` (`tech-docs.md` § No history). Update **Batch**, mark slice `✅` in `evolve/<packet>/queue.md` and `evolve/state.md`, print progress note. Intake `evolve/inbox/*.md` items for new packets at slice boundaries without disrupting the active batch.

For `Run: all`, see § Run all. For `Run: slice`, enter Release Gate when: all **Queue** `✅` · Batch reaches 3 slices or ~1,000 prod lines · Batch has a **Judge** change. Else Stage 3.

## Context

`evolve/state.md` stays current after every step:
- Compacted → re-read this skill + `evolve/state.md`, resume at **Position** (Stage 0).
- `< 20 %` context left → finish step, save state, clear `Session: none`, stop `budget` (`continue with /evolve resume`).
- Else → re-read this skill + `evolve/state.md` at each slice start (Stage 3) before editing.

## Run all

Build every selectable slice of the active packet on explicit request (`/evolve all`, "build all slices in one go", "alle Slices am Stück"):
- Spec Gate, Commit Stop, `on-hold`, and uncommitted foreign deps still stop; `Run: all` survives resume.
- After Stage 5, loop to Stage 3 ignoring batch size / **Judge** triggers; stop at Release Gate once zero `⬜`/`🚧` remain (**Judge** items first in batch head).
- Blocked slice → card it, continue next `⬜`. None left: Release Gate if **Batch** has slices (with open cards), else Decision Gate.

## Release Gate and Commit Stop

Show briefing head (`evolve/<packet>/briefing_<slice>.md` or batch head `evolve/<packet>/briefing.md`), **What changed**, **Architecture**, **Concept**, and conditional **What happens next** in chat with link. Set `gate-release`, clear `Session: none`, stop (`gate`).
- **Provisional check:** if any waiting card in `evolve/open.md` for `Packet: <packet>` carries `Built with: <option> (provisional)`, show it in full and state that `accept` is blocked until answered (different answer transitions `gate-release → building` and queues a rework slice).
- **Discovered behavior:** if the person replies `include` for any item under **Discovered / proposed requirements**, add it as an `active` requirement + test card to `spec/` and `evolve/<packet>/ids.txt`, mark its proving test, and include it in the Commit Stop `accept`; omitted items stay code-only (or revert if requested).
- **Accept → Commit Stop:** follow § Safety stops item 2 (clean-state checks, scoped `accept` for built slices + `--planned` preserved for unstarted slices, `evolve/<packet>/commit_message.md`, `evolve/<packet>/commit_paths.txt`, optional `evolve/handoffs/<packet>_to_<target>.md`, stop `commit-stop`).
- **Committed:** handled in Stage 0 (`committed [<packet>]`).
- **Change:** treat as new input → Stage 1.

## Progress note

Format: `tech-reporting.md` § Progress note (Lead only). Print at: Stage 0 resumed · Spec Gate approved · slice `planned → due` · card tests red · Builder handoff checked · step closed/stopped · slice blocked · inbox drop saved · Stage 5 `✅` · Commit Stop · hold/foreign-dep stop. `{Items}` prints **Queue** at Spec Gate, slice block, Stage 5 `✅`, Commit Stop, and run report.

## Completion

Closed stop set: `gate` (Spec / Release Gate) · `commit-stop` · `waiting` (Decision Gate, `on-hold`, foreign dep) · `session-conflict` · `budget` · `idle`. Clear `Session: none` before exiting only when this session acquired it (never touch `Session:` on `/evolve status`, parallel-dictation `idle`, or `session-conflict`), and end with the run report (`tech-reporting.md`).
