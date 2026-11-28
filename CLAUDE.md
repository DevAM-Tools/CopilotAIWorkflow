# Claude Code bootstrap

Rules and skills are **not** duplicated here. The single source of truth is under `.github/`.

@.github/copilot-instructions.md

If `custom_instructions.md` exists at the repository root, read and apply it (Section 1 above). Missing is not an error.

## Workflow entry in Claude Code

- Skills live in [`.claude/skills/`](.claude/skills/) (`<name>/SKILL.md`); each points to its
  [`.github/skills/`](.github/skills/) file. Cursor, VS Code, and Google Antigravity read the same folder, so there is
  one set of pointers for all four tools.
- Invoke a workflow by skill name (`/workflow-evolve`, `/workflow-dream`, `/workflow-plan`, `/workflow-implement`, `/workflow-review`, `/workflow-docs-repair`, `/workflow-port-dotnet-rust`, `/workflow-port-dotnet-rust-loop`, …) or by its natural-language trigger from Section 6 above. Short names such as `/review` or `/plan` may belong to built-in Claude Code commands; the `/workflow-*` name always reaches the repository workflow.
- Before planning, implementation, or review edits, run the Tech Load Protocol (Section 3) by reading the matching `.github/skills/*.md` files with `Read`.

## Tool mapping

- File reads (Section 3) use `Read`. Subagents (Section 4.14, [`workflow-evolve.md`](.github/skills/workflow-evolve.md) § Builder) use `Agent`.
- Section 4.11 (Git read-only) applies to every Bash and PowerShell call.
- Integrated browser (Section 4.8): the desktop app browser pane; in the CLI and the VS Code extension, the Claude in Chrome tools when connected. Without either, say so once and use a headless trace; headed Playwright only when the person asks to watch ([`tech-playwright.md`](.github/skills/tech-playwright.md)).
- Follow [Section 4.7](.github/copilot-instructions.md#47-repository) for commands and scripts.
