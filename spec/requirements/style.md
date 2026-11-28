# Requirements — CSharpStyleChecker (CSC001 formatting)

Only the 3.1.0 `CSC001` line-length formatting capability, safety guarantees, packaging contract, and workflow-kit
instructions are specified here; earlier rules (`CSC001` detection through `CSC009`) predate `spec/`. Visible line
length counts code, comments, and interpolation holes while masking string and character literal contents (`CSC001`).

## User stories

- As an agent or developer, I run `dotnet format analyzers` for `CSC001` after C# edits, so that overlong code lines
  and simple standalone prose comments wrap to the project width without ever damaging program meaning, literals, or
  comments. → REQ-STYLE-WRAP-CODE, REQ-STYLE-WRAP-MULTIPASS, REQ-STYLE-WRAP-COMMENTS, REQ-STYLE-PRESERVE-UNSAFE,
  REQ-STYLE-SEMANTIC-EQUIVALENCE
- As a maintainer, I adopt `CSharpStyleChecker` `3.*` and follow the C# skill instructions, so that line-length
  checking and formatting share one width rule and need no `Roslynator` reference. → REQ-STYLE-RESPECT-WIDTH,
  REQ-STYLE-WORKSPACE-ISOLATION, REQ-STYLE-SINGLE-PACKAGE, REQ-STYLE-KIT-INSTRUCTIONS

### Code and comment wrapping

- **REQ-STYLE-WRAP-CODE** — The package shall wrap C# code lines that exceed the configured maximum visible line
    length at syntactic break points outside string and character literals (non-empty argument, parameter, attribute,
    tuple, and initializer lists; member and conditional-access chains; binary and null-coalescing operators including
    `+` between joined string segments; conditional and switch-expression arms; assignments, expression bodies,
    `return` statements, base lists, and `where` constraints) without changing program semantics, deleting trivia, or
    introducing `CSC002`–`CSC009` violations.
  - **Done when:** A developer runs the `CSC001` formatter on a C# source containing overlong lines for each listed
    construct (including a `return` conditional `?:` expression, an Allman-braced switch expression, `+`-joined
    `Invariant($"…" + $"…")` segments, and a long code line with a short trailing `//` comment) and compilation with
    all `CSharpStyleChecker` rules reports zero `CSC001`–`CSC009` diagnostics with the trailing comment preserved.
  - **State:** active · **Met:** ✅
  - **Proof:** test
  - **Built in:** [`src/CSharpStyleChecker.CodeFixes/CodeLineWrapper.cs`](../../src/CSharpStyleChecker.CodeFixes/CodeLineWrapper.cs) `CodeLineWrapper.TryWrapCodeLine`, [`src/CSharpStyleChecker.CodeFixes/LineLengthCodeFixProvider.cs`](../../src/CSharpStyleChecker.CodeFixes/LineLengthCodeFixProvider.cs) `LineLengthCodeFixProvider.RegisterCodeFixesAsync`
- **REQ-STYLE-WRAP-MULTIPASS** — The package shall wrap an overlong line that requires multiple breaks down to or
    below the configured width within one formatter invocation whenever safe break points exist, and a second
    formatter invocation on the result shall make no further changes.
  - **Done when:** A developer runs the `CSC001` formatter once on a 280-character chained call or binary expression,
    observes every resulting line at or below 120 visible characters, and runs the formatter a second time on that
    output with zero text changes produced.
  - **State:** active · **Met:** ✅
  - **Proof:** test
  - **Built in:** [`src/CSharpStyleChecker.CodeFixes/LineLengthFixAllProvider.cs`](../../src/CSharpStyleChecker.CodeFixes/LineLengthFixAllProvider.cs) `LineLengthFixAllProvider.GetFixAsync`, [`src/CSharpStyleChecker.CodeFixes/LineWrapper.cs`](../../src/CSharpStyleChecker.CodeFixes/LineWrapper.cs) `LineWrapper.TryWrapDocument`
- **REQ-STYLE-WRAP-COMMENTS** — The package shall wrap standalone `//` and `///` prose comment lines at whitespace
    between words when visible line length exceeds the configured maximum, repeating the line's leading indentation and
    comment prefix (`// ` or `/// `) without splitting inside any `<!-- … -->` XML comment, `<c>…</c>` inline-code
    span, `<…>` XML tag, or `[…](…)` Markdown link.
  - **Done when:** A developer runs the `CSC001` formatter on a 150-character `/// <summary>` line containing
    `<see cref="…"/>`, `<param name="…">`, and `<c>x => y</c>` markup and on a 140-character standalone `//` comment,
    and sees every resulting line at or below 120 visible characters with intact markup and zero XML-documentation
    compiler warnings.
  - **State:** active · **Met:** ✅
  - **Proof:** test
  - **Built in:** [`src/CSharpStyleChecker.CodeFixes/CommentLineWrapper.cs`](../../src/CSharpStyleChecker.CodeFixes/CommentLineWrapper.cs) `CommentLineWrapper.TryWrapStandaloneComment`
- **REQ-STYLE-PRESERVE-UNSAFE** — The package shall leave lines and spans unchanged when wrapping could alter meaning,
    detach comments, or break structure: interiors of any string or character literal token (regular, verbatim, raw, or
    interpolated, including `{…}` interpolation holes at any nesting depth), multi-line `/* … */` block comments,
    trailing `//` comments on short or unbreakable code lines, structured comment lines (`<code>` or fenced blocks,
    Markdown tables, list bullets, `Sync:` couplers), preprocessor directives, inactive `#if`/`#else` conditional
    blocks, files containing `#line` directives, syntax trees with C# parse errors, empty argument/parameter lists, and
    lines where no candidate break strictly reduces the maximum visible line length.
  - **Done when:** A developer runs the `CSC001` formatter on inputs covering each listed case (including a 200-char
    masked string literal, an overlong lambda inside an interpolation hole, an overlong line inside `#if FALSE`, a file
    with `#line 10`, a short statement with an overlong trailing `//` comment above `{`, an overlong `///` `Sync:`
    line, an empty-argument call `VeryLongMethod()`, a deeply indented line under a tiny width limit, and a syntax
    error), and every one of those lines remains byte-for-byte unchanged.
  - **State:** active · **Met:** ✅
  - **Proof:** test
  - **Built in:** [`src/CSharpStyleChecker.CodeFixes/LineWrapper.cs`](../../src/CSharpStyleChecker.CodeFixes/LineWrapper.cs) `LineWrapper.TryWrapDocument`, [`src/CSharpStyleChecker.CodeFixes/PostWrapValidator.cs`](../../src/CSharpStyleChecker.CodeFixes/PostWrapValidator.cs) `PostWrapValidator.CanAttemptFormatting`, [`src/CSharpStyleChecker.CodeFixes/CodeLineWrapper.cs`](../../src/CSharpStyleChecker.CodeFixes/CodeLineWrapper.cs) `CodeLineWrapper.TryWrapCodeLine`
- **REQ-STYLE-SEMANTIC-EQUIVALENCE** — The package shall verify fail-closed before accepting any formatted edit that
    the updated syntax tree is structurally equivalent to the original syntax tree, contains the exact same token
    sequence and token values, introduces zero C# parse or XML-documentation diagnostics, and preserves all
    preprocessor directives, inactive conditional blocks, block comments, and comment word sequences; any edit failing
    verification shall be discarded without modifying the document.
  - **Done when:** Automated verification confirms structural AST equivalence, identical token streams, conserved
    comment words, and identical compiled IL across all wrapped constructs, and fault-injection tests confirm that
    candidate edits mutating a token value, altering AST structure, dropping a comment word, or breaking XML doc syntax
    are rejected leaving the original text untouched.
  - **State:** active · **Met:** ✅
  - **Proof:** test
  - **Built in:** [`src/CSharpStyleChecker.CodeFixes/PostWrapValidator.cs`](../../src/CSharpStyleChecker.CodeFixes/PostWrapValidator.cs) `PostWrapValidator.IsSafeTransformation`
- **REQ-STYLE-RESPECT-WIDTH** — The package shall wrap lines to `build_property.csc_max_line_length` from
    `.editorconfig` when set to a positive integer (falling back to 120 otherwise) and shall preserve each file's
    existing line-ending sequence (`LF` or `CRLF`).
  - **Done when:** A developer configures `build_property.csc_max_line_length = 80` in `.editorconfig` for both an
    `LF`-only file and a `CRLF`-only file, runs the `CSC001` formatter, and sees all wrapped lines at or below 80
    visible characters with no mixed line endings introduced.
  - **State:** active · **Met:** ✅
  - **Proof:** test
  - **Built in:** [`src/CSharpStyleChecker/Helpers/LineLengthConfig.cs`](../../src/CSharpStyleChecker/Helpers/LineLengthConfig.cs) `LineLengthConfig.GetMaxLineLength`, `LineLengthConfig.DetectNewLine`

### Packaging, concurrency, and instructions

- **REQ-STYLE-CONCURRENT-SAFE** — The package shall exhibit deterministic, thread-safe formatting with no shared
    mutable state when formatting multiple documents in parallel.
  - **Done when:** Concurrent formatting runs across 16 documents in parallel complete without exceptions and produce
    character-identical output on repeated runs.
  - **State:** active · **Met:** ✅
  - **Proof:** test
  - **Built in:** [`src/CSharpStyleChecker.CodeFixes/LineLengthCodeFixProvider.cs`](../../src/CSharpStyleChecker.CodeFixes/LineLengthCodeFixProvider.cs) `LineLengthCodeFixProvider`, [`src/CSharpStyleChecker.CodeFixes/LineLengthFixAllProvider.cs`](../../src/CSharpStyleChecker.CodeFixes/LineLengthFixAllProvider.cs) `LineLengthFixAllProvider`
- **REQ-STYLE-WORKSPACE-ISOLATION** — The analyzer assembly shall reference no workspace or code-fix assembly, and the
    code-fix assembly shall export the shared `CSC001` code-fix provider without defining compiler analyzers or
    referencing the analyzer assembly at run time.
  - **Done when:** Automated inspection of the built assemblies confirms zero `Workspaces` or `CodeFixes` references on
    `CSharpStyleChecker.dll`, confirms `[ExportCodeFixProvider]` with zero `DiagnosticAnalyzer` types and zero
    `CSharpStyleChecker` assembly reference on `CSharpStyleChecker.CodeFixes.dll`, and runs all nine rules plus the
    `CSC001` batch fix end-to-end to zero diagnostics.
  - **State:** active · **Met:** ✅
  - **Proof:** test
  - **Built in:** [`src/CSharpStyleChecker/CSharpStyleChecker.csproj`](../../src/CSharpStyleChecker/CSharpStyleChecker.csproj) `CSharpStyleChecker`, [`src/CSharpStyleChecker.CodeFixes/CSharpStyleChecker.CodeFixes.csproj`](../../src/CSharpStyleChecker.CodeFixes/CSharpStyleChecker.CodeFixes.csproj) `CSharpStyleChecker.CodeFixes`
- **REQ-STYLE-SINGLE-PACKAGE** — The `CSharpStyleChecker` 3.1.0 NuGet package and repository build targets shall ship
    and wire `CSharpStyleChecker.dll`, `CSharpStyleChecker.CodeFixes.dll`, and `ExitPoints.dll` together so that both
    external `PackageReference` consumers and repository projects format `CSC001` and compile cleanly without a second
    package.
  - **Done when:** A developer packs `CSharpStyleChecker` 3.1.0, confirms the `.nupkg` archive lists all three
    assemblies under `analyzers/dotnet/cs/` and no stray files, formats an overlong file via `dotnet format analyzers`
    with `--diagnostics CSC001` both in the repository sample (`UseNuGetPackage=true`) and under repository build
    targets, and builds in Release with 0 warnings and 0 errors.
  - **State:** active · **Met:** ✅
  - **Proof:** demo — `dotnet pack` empties `bin/Release` and cannot run inside the live test host; verified on the
    packed `.nupkg` and sample project
  - **Built in:** [`src/CSharpStyleChecker/CSharpStyleChecker.csproj`](../../src/CSharpStyleChecker/CSharpStyleChecker.csproj) `VersionPrefix`, [`Directory.Build.targets`](../../Directory.Build.targets) `CSharpStyleCheckerCodeFixesProjectPath`
- **REQ-STYLE-KIT-INSTRUCTIONS** — The C# and solution skills, skill pointers, README, and package documentation shall
    prescribe applying `CSC001` formatting via `dotnet format analyzers` and verifying via `dotnet build -c Release`
    with `CSharpStyleChecker` `3.*` (`3.1.0`+), without referencing `Roslynator.Formatting.Analyzers`, `RCS0056`, or a
    second `--verify-no-changes` pass.
  - **Done when:** A reviewer reads the C# skill, solution skill, skill pointer, repository README, and package
    documentation, confirms the `CSC001` formatter commands and `3.1.0` release notes, and verifies zero matches for
    `Roslynator` or `RCS0056` outside historical changelog entries.
  - **State:** active · **Met:** ✅
  - **Proof:** review — prose instructions and pointer descriptions verified by grep and the Docs review hunt
  - **Built in:** [`.github/skills/tech-csharp.md`](../../.github/skills/tech-csharp.md) `Line length and formatting`, [`.github/skills/tech-solution.md`](../../.github/skills/tech-solution.md) `CSharpStyleChecker`, [`.claude/skills/tech-csharp/SKILL.md`](../../.claude/skills/tech-csharp/SKILL.md) `tech-csharp`
