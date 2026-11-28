# Test cards — CSharpStyleChecker (CSC001 formatting)

### TEST-STYLE-WRAP-LISTS

- **Proves:** REQ-STYLE-WRAP-CODE
- **Class:** happy
- **Layer:** unit
- **Content:** C# sources with overlong (>120 visible characters) non-empty method argument lists, method and
    constructor parameter lists, attribute argument lists, tuple expressions, and collection/object initializers
    (including a long code line with a short trailing `//` comment) are formatted with `LineLengthCodeFixProvider`.
    Every wrapped line measures at most 120 visible characters, continues with +4 spaces indentation, keeps the
    trailing `//` comment attached to its code without detaching it onto the next statement, and passes all nine
    `CSharpStyleChecker` analyzers (`CSC001`–`CSC009`) and C# compilation with zero diagnostics. Catches broken comma
    placement, empty-paren `(\n)` splits, wrong continuation indentation, and lost trailing trivia.
- **State:** active · **Status:** ✅

### TEST-STYLE-WRAP-EXPRESSIONS

- **Proves:** REQ-STYLE-WRAP-CODE
- **Class:** happy
- **Layer:** unit
- **Content:** C# sources with overlong member-access (`.`) and conditional-access (`?.`) chains, binary and
    null-coalescing (`??`) chains including `+`-joined `Invariant($"…" + $"…")` segments, a `return` conditional `?:`
    expression (including nested `a ? b : c ? d : e`), a single-line switch expression with pattern braces, an
    assignment (`=`), an expression-bodied member (`=>`), a base-type list (`:`), and a generic `where` constraint
    clause are formatted with `LineLengthCodeFixProvider`. Conditional `?:` breaks before `?` and `:` onto separate
    lines and switch expressions place `{` and `}` in Allman style with one arm per line so `CSC006` stays clean,
    `+`-joined interpolations break before `+` outside the string tokens so `CSC009` stays clean, and every resulting
    line is at most 120 visible characters. Catches operator breaks on the wrong side, K&R switch braces, and
    `CSC006`/`CSC009` regressions.
- **State:** active · **Status:** ✅

### TEST-STYLE-WRAP-MULTIPASS

- **Proves:** REQ-STYLE-WRAP-MULTIPASS
- **Class:** collection
- **Layer:** unit
- **Content:** Three documents: 0 overlong lines, 1 overlong line (150 visible characters), and 2 overlong lines
    including a 280-character chained call/binary expression requiring at least three line breaks. One `FixAll` run
    leaves the 0-violation document unchanged, wraps the 1-line and 2-line documents so every line measures at most
    120 visible characters in that single invocation, and a second `FixAll` invocation on the formatted result produces
    zero text changes. Catches single-pass `BatchFixer` truncation, colliding multi-line edits, and non-idempotent
    re-wrapping.
- **State:** active · **Status:** ✅

### TEST-STYLE-WRAP-COMMENTS

- **Proves:** REQ-STYLE-WRAP-COMMENTS
- **Class:** happy
- **Layer:** unit
- **Content:** Overlong standalone `/// <summary>…</summary>` lines containing `<see cref="Dictionary{TKey, TValue}"/>`,
    `<param name="…">`, `<!-- … -->`, `<c>x => y</c>` (with `>` inside `<c>`), and `[text](url)` spans, plus
    standalone `//` prose comments, are formatted. Lines wrap at whitespace between words and repeat their leading
    indentation plus `/// ` or `// `; none of the protected XML, inline-code, or link spans is split internally; all
    comment words remain in exact order; and compilation with `DocumentationMode.Diagnose` and
    `GenerateDocumentationFile` enabled emits zero XML-doc warnings (`CS1570`, `CS1574`, `CS1587`). Catches split XML
    tags and premature `>` tag-close inside `<c>x => y</c>`.
- **State:** active · **Status:** ✅

### TEST-STYLE-PRESERVE-UNSAFE

- **Proves:** REQ-STYLE-PRESERVE-UNSAFE
- **Class:** error
- **Layer:** unit
- **Content:** Inputs containing a 200-character masked regular, raw, and interpolated string literal, an overlong
    block lambda inside an interpolation hole `$$"""…{{items.Where(x => { if (a && b) return true; return false; })}}…"""`,
    an overlong `/* … */` block comment, a short `if (ok)` line with an overlong trailing `//` comment before `{`,
    `///` lines with `<code>`, a Markdown table row `| a | b |`, a `- ` list item, and a `Sync:` coupler, a `#if`
    directive, an overlong code/comment line inside an inactive `#if FALSE … #endif` block (`DisabledTextTrivia`), a
    file containing a `#line 10` directive, an overlong empty-argument call `VeryLongPrefix.Method()`, an overlong
    single-identifier declaration, a deeply indented statement under `build_property.csc_max_line_length = 10` where no
    split strictly reduces maximum visible line length, and a source tree with a C# syntax error (`CS1002`) are passed
    to both single-diagnostic code-fix registration and `FixAll`. Every unsafe or unshrinkable line remains
    byte-for-byte unchanged without throwing. Catches literal/comment corruption, detached trailing comments before
    `{`, edits inside unparsed `#if FALSE` blocks, shifted `#line` mappings, and destructive edits on broken syntax.
- **Out:** trust-boundary class (`CSharpStyleChecker` runs in-process on local developer source files with no network
    or untrusted external boundary; malformed `.editorconfig` values are covered in `TEST-STYLE-BOUNDARY-WIDTH`)
- **State:** active · **Status:** ✅

### TEST-STYLE-SEMANTIC-EQUIVALENCE

- **Proves:** REQ-STYLE-SEMANTIC-EQUIVALENCE
- **Class:** error
- **Layer:** unit
- **Content:** First, formatting a composite C# class covering every supported code and comment wrap asserts
    `SyntaxFactory.AreEquivalent(originalRoot, formattedRoot, topLevel: false)`, identical `DescendantTokens` sequences
    (`RawKind`, `Text`, `ValueText`), conserved comment word sequences, and identical emitted PE method IL byte arrays
    when compiled in-memory with `CSharpCompilation.Emit` (`DebugInformationFormat` omitted / deterministic Release IL).
    Second, fault-injection tests pass candidate trees directly to `PostWrapValidator.IsSafeTransformation` with (a) one
    altered character inside a string token, (b) one dropped token, (c) changed operator grouping, (d) a broken XML doc
    tag producing `CS1570` under `DocumentationMode.Diagnose`, (e) a mutated `#if` directive or `DisabledTextTrivia`,
    and (f) a dropped word in a `//` or `///` comment, asserting `PostWrapValidator` returns `false` on every faulted
    candidate. Catches any wrapper bug that could silently alter tokens, AST semantics, XML validity, directives, or
    comments.
- **State:** active · **Status:** ✅

### TEST-STYLE-BOUNDARY-WIDTH

- **Proves:** REQ-STYLE-RESPECT-WIDTH
- **Class:** boundary
- **Layer:** unit
- **Content:** Documents with lines of exactly 120 and 121 visible characters at default settings, lines of 80 and 81
    visible characters with `.editorconfig` `build_property.csc_max_line_length = 80`, invalid `.editorconfig` values
    (`0`, `-5`, `not-a-number` falling back to 120), an `LF`-only document, and a `CRLF`-only document are formatted.
    Lines at the exact limit (120 and 80) register zero code actions (`absence`), lines one above (121 and 81) wrap to
    at most the limit, invalid settings use 120, and `LF`-only and `CRLF`-only files retain uniform line endings.
    Catches off-by-one `>=` comparisons and hardcoded `CRLF` breaks on Unix files.
- **State:** active · **Status:** ✅

### TEST-STYLE-CONCURRENT-FORMAT

- **Proves:** REQ-STYLE-CONCURRENT-SAFE
- **Class:** concurrency
- **Layer:** unit
- **Content:** One shared `LineLengthCodeFixProvider` and its `FixAllProvider` format 16 distinct multi-violation
    documents concurrently across parallel tasks over multiple rounds. Every task completes without exceptions and
    yields the exact character-for-character output of a sequential baseline. Catches accidental shared mutable state
    in the provider or helpers.
- **State:** active · **Status:** ✅

### TEST-STYLE-WORKSPACE-ISOLATION

- **Proves:** REQ-STYLE-WORKSPACE-ISOLATION
- **Class:** absence
- **Layer:** unit
- **Content:** Reflection and MEF composition inspect `CSharpStyleChecker.dll` and `CSharpStyleChecker.CodeFixes.dll`:
    `CSharpStyleChecker.dll` has zero assembly references to `Microsoft.CodeAnalysis.Workspaces` or
    `CSharpStyleChecker.CodeFixes`; `CSharpStyleChecker.CodeFixes.dll` has zero `DiagnosticAnalyzer` types, zero
    assembly reference to `CSharpStyleChecker`, and exports `LineLengthCodeFixProvider` with `[ExportCodeFixProvider]`
    and `[Shared]` for `CSC001`; running `CompilationWithAnalyzers` with all nine `CSharpStyleChecker` analyzers
    followed by `LineLengthCodeFixProvider`'s `FixAllProvider` in an `AdhocWorkspace` yields a clean compilation with
    zero diagnostics. Catches `RS1038` regressions, runtime `AssemblyLoadContext` coupling, and broken MEF export
    metadata.
- **State:** active · **Status:** ✅
