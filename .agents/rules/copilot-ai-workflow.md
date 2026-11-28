---
trigger: always_on
description: CopilotAIWorkflow bootstrap for Google Antigravity - workflow entry and tool mapping.
---

# Copilot AI Workflow (Google Antigravity)

Rules and skills are **not** duplicated here. The single source of truth is under `.github/`.

Read `.github/copilot-instructions.md` from the repository root in full and apply it.
If `custom_instructions.md` exists at the repository root, read and apply it (Section 1). Missing is not an error.

## Workflow entry

- Skills: `.agents/skills.json` adds every pointer in `.claude/skills/` to the workspace skills. Each `SKILL.md` points
  to its `.github/skills/<name>.md` file.
- Invoke a workflow by skill name (`/workflow-evolve`, `/workflow-dream`, `/workflow-plan`, `/workflow-implement`,
  `/workflow-review`, `/workflow-docs-repair`, `/workflow-port-dotnet-rust`, `/workflow-port-dotnet-rust-loop`, …) or
  by its natural-language trigger from Section 6. The `/workflow-*` name always reaches the repository workflow.
- Before planning, implementation, or review edits, run the Tech Load Protocol (Section 3) by reading the matching
  `.github/skills/*.md` files with `read_file` (`view_file` in Antigravity IDE).

## Tool mapping

- File reads (Section 3) use `read_file` in the VS Code extension, App, and CLI, and `view_file` in Antigravity IDE.
- Subagents (Section 4.14, `.github/skills/workflow-evolve.md` § Builder) are `invoke_subagent` and `define_subagent`,
  including the built-in `research`, `browser`, and `self` subagents.
- Section 4.11 (Git read-only) applies to every `run_command` call, under every permission preset (Auto and Turbo
  included).
- Integrated browser (Section 4.8): `.github/skills/tech-playwright.md` § Integrated browser.
- Follow Section 4.7 of `.github/copilot-instructions.md` for commands and scripts.
