# Spec — CopilotAIWorkflow tools

The agent-workflow kit asks agents to keep requirements, test content, tests, and code connected, and to enforce C#
style rules including the 120-character line limit without extra third-party formatter packages. Nothing checked the
spec links before ReqTrace, and C# line-length formatting previously required an external Roslynator package whose raw
character count conflicted with CSC001 literal masking.

## User groups

- Agent — runs the tools and formatters after each change; needs deterministic automatic fixes where safe and exact
  findings where manual edits are required, without noise from unrelated work.
- Maintainer — decides at the gates and consumes the NuGet packages in projects; needs one C# style package and clear
  packets showing what changed in meaning.

## Boundary

The tools and analyzers run on a developer or CI machine offline, on demand or during build and formatting. ReqTrace
reads files under `spec/`, test source files, and test result files, and writes only `spec/trace.lock`.
CSharpStyleChecker runs inside the C# compiler during build and inside the Roslyn workspace host during
`dotnet format analyzers` or IDE code actions, reading `.cs` sources and `.editorconfig` and returning formatted
document edits to the host.

## In scope

Reading the spec strictly; checking links between requirements, test content, and tests; detecting what changed since
the last accepted state; scoped accept, check, report, and planned/due proof states; reading test evidence; telling agent and maintainer the result; wrapping overlong C# code
lines and safe single-line prose comments for `CSC001` inside the single `CSharpStyleChecker` package; documenting
`CSC001` formatting in the workflow kit.

## Out of scope

Judging whether a test really proves a requirement; judging whether code fits a requirement; running tests or builds
from ReqTrace; splitting string or character literals automatically; reflowing multi-line block comments or structured
XML documentation blocks.

## Areas

| Area | Requirements | Tests | Covers |
|------|--------------|-------|--------|
| Trace | [trace](requirements/trace.md) | [trace](tests/trace.md) | Checking the connections between requirements, test content, and tests |
| Gaps | [gaps](requirements/gaps.md) | [gaps](tests/gaps.md) | Pilot: the exit codes of the ExitPointGaps gate |
| Style | [style](requirements/style.md) | [style](tests/style.md) | CSharpStyleChecker 3.1.0 CSC001 line-length formatting and kit instructions |
