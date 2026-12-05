# ReqTrace

[![NuGet Version](https://img.shields.io/nuget/v/ReqTrace)](https://www.nuget.org/packages/ReqTrace/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/ReqTrace)](https://www.nuget.org/packages/ReqTrace/)
[![MIT licensed](https://img.shields.io/badge/license-MIT-blue.svg)](https://github.com/DevAM/CopilotAIWorkflow/blob/main/LICENSE)

Dotnet tool that checks that every requirement reaches a test that ran and passed. It reads requirements and test cards in `spec/`, finds card markers in C#, Python, and Rust tests, compares everything with the accepted baseline in `spec/trace.lock` (`planned` or `due`), and reads TRX test results. Only in-scope new or changed entries fail; planned and unchanged gaps are counted. Part of [CopilotAIWorkflow](https://github.com/DevAM/CopilotAIWorkflow).

```bash
dotnet new tool-manifest
dotnet tool install ReqTrace --version 0.3.0
dotnet tool run reqtrace check --results artifacts/trace-results
```

Exit codes: `0` no error · `1` at least one error, each with file, line, and fix · `2` usage or unreadable input.

| Command | Use it |
|---------|--------|
| `reqtrace check [--only <ID\|AREA\|@file>]... [--results <path>] [--json]` | After every change to the spec or tests |
| `reqtrace show <ID>` | Before changing a requirement or test: what depends on it |
| `reqtrace report [--only <ID\|AREA\|@file>]...` | At a gate or status check: paste its output |
| `reqtrace status [--only <ID\|AREA\|@file>]... [--open] [--json]` | Inventory and progress view by area plus grouped open/to-do IDs |
| `reqtrace accept [--only <ID\|AREA\|@file>]... [--planned] [--allow-gap "<reason>"]` | Only after a person approved the scope |
| `reqtrace due --only <ID\|AREA\|@file>...` | When build starts for a `planned` scope |
| `reqtrace confirm <TEST-ID> --note "<what was checked>"` | After checking that a card still proves a changed requirement |
| `reqtrace syntax [requirement\|card\|marker\|ignore]` | After a form finding, or before the first entry: prints the form the tool reads, also outside a repository |

Test markers, one per test:

```csharp
[Test, Property("Card", "TEST-EXPORT-CREATE")]
```

```python
@pytest.mark.card("TEST-EXPORT-CREATE")
```

```rust
// card: TEST-EXPORT-CREATE
```

Spec format: `reqtrace syntax`, and in full [tech-spec.md](https://github.com/DevAM/CopilotAIWorkflow/blob/main/.github/skills/tech-spec.md). Setup and use in agent workflows: [tech-reqtrace.md](https://github.com/DevAM/CopilotAIWorkflow/blob/main/.github/skills/tech-reqtrace.md). Reference: [docs/agents.md](https://github.com/DevAM/CopilotAIWorkflow/blob/main/docs/agents.md). Changes: [CHANGELOG](https://github.com/DevAM/CopilotAIWorkflow/blob/main/src/ReqTrace/CHANGELOG.md).

## Requirements

.NET 10 SDK. Verified on Windows x64 and Linux x64; macOS and ARM64 are not verified yet.

## License

MIT. See [LICENSE](https://github.com/DevAM/CopilotAIWorkflow/blob/main/LICENSE).
