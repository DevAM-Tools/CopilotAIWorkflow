// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace CSharpStyleChecker.CodeFixes;

/// <summary>
/// Fail-closed equivalence verifier ensuring a formatted <see cref="SyntaxTree"/> preserves exact C# tokens, AST
/// structure, XML-documentation validity, preprocessor directives, block comments, and comment word sequences.
/// Stateless and thread-safe across concurrent workspace operations.
/// </summary>
/// <seealso cref="LineWrapper"/>
internal static class PostWrapValidator
{
    #region Pre-flight checks

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="root"/> has zero C# syntax errors and contains no
    /// <c>#line</c> directives whose line mappings would shift on wrap.
    /// </summary>
    /// <param name="root">Syntax tree root to inspect; caller guarantees non-null.</param>
    /// <returns><see langword="true"/> when formatting may proceed safely on this tree.</returns>
    public static bool CanAttemptFormatting(SyntaxNode root)
    {
        foreach (Diagnostic diagnostic in root.GetDiagnostics())
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error)
            {
                return false;
            }
        }

        if (root.ContainsDirectives)
        {
            for (DirectiveTriviaSyntax? directive = root.GetFirstDirective();
                directive is not null;
                directive = directive.GetNextDirective())
            {
                if (directive.IsKind(SyntaxKind.LineDirectiveTrivia)
                    || directive.IsKind(SyntaxKind.LineSpanDirectiveTrivia))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="span"/> overlaps an inactive <c>#if</c>/<c>#else</c>
    /// conditional-compilation region (<see cref="SyntaxKind.DisabledTextTrivia"/>).
    /// </summary>
    /// <param name="root">Syntax tree root to inspect; caller guarantees non-null.</param>
    /// <param name="span">Line text span to test.</param>
    /// <returns><see langword="true"/> when any inactive conditional text intersects <paramref name="span"/>.</returns>
    public static bool IntersectsDisabledText(SyntaxNode root, TextSpan span)
    {
        if (!root.ContainsDirectives)
        {
            return false;
        }

        foreach (SyntaxTrivia trivia in root.DescendantTrivia(span, descendIntoTrivia: false))
        {
            if (trivia.IsKind(SyntaxKind.DisabledTextTrivia) && trivia.Span.IntersectsWith(span))
            {
                return true;
            }
        }

        return false;
    }

    #endregion

    #region Post-wrap fail-closed equivalence gate

    /// <summary>
    /// Pre-parsed original syntax root and extracted trivia snapshot reused across multi-pass validation so the
    /// original file is parsed once instead of on every pass. Immutable value holder; safe across calls.
    /// </summary>
    internal readonly struct Baseline
    {
        /// <summary>Creates an immutable baseline snapshot for <see cref="IsSafeCandidate"/>.</summary>
        /// <param name="diagnoseOptions">Parse options with <see cref="DocumentationMode.Diagnose"/>.</param>
        /// <param name="root">Original syntax root parsed under <paramref name="diagnoseOptions"/>.</param>
        /// <param name="diagnosticCounts">
        /// Original diagnostic counts by ID, or <see langword="null"/> when zero diagnostics exist.
        /// </param>
        /// <param name="verbatimTrivia">Directives, disabled text, and block comments from the original root.</param>
        /// <param name="lineCommentWords">Ordered words from <c>//</c> comments in the original root.</param>
        /// <param name="docCommentWords">Ordered words from <c>///</c> comments in the original root.</param>
        public Baseline(
            CSharpParseOptions diagnoseOptions,
            SyntaxNode root,
            Dictionary<string, int>? diagnosticCounts,
            List<(int Kind, string Text)> verbatimTrivia,
            List<string> lineCommentWords,
            List<string> docCommentWords)
        {
            DiagnoseOptions = diagnoseOptions;
            Root = root;
            DiagnosticCounts = diagnosticCounts;
            VerbatimTrivia = verbatimTrivia;
            LineCommentWords = lineCommentWords;
            DocCommentWords = docCommentWords;
        }

        /// <summary>Parse options with <see cref="DocumentationMode.Diagnose"/> applied to candidates.</summary>
        public CSharpParseOptions DiagnoseOptions { get; }

        /// <summary>Original syntax root parsed under <see cref="DiagnoseOptions"/>.</summary>
        public SyntaxNode Root { get; }

        /// <summary>Original diagnostic counts keyed by ID, or <see langword="null"/> when clean.</summary>
        public Dictionary<string, int>? DiagnosticCounts { get; }

        /// <summary>Ordered verbatim trivia (directives, disabled text, block comments) of the original root.</summary>
        public List<(int Kind, string Text)> VerbatimTrivia { get; }

        /// <summary>Ordered whitespace-delimited words from <c>//</c> comments in the original root.</summary>
        public List<string> LineCommentWords { get; }

        /// <summary>Ordered whitespace-delimited words from <c>///</c> comments in the original root.</summary>
        public List<string> DocCommentWords { get; }
    }

    /// <summary>
    /// Parses <paramref name="originalTree"/> once under <see cref="DocumentationMode.Diagnose"/> and captures its
    /// diagnostic counts and trivia lists for repeated <see cref="IsSafeCandidate"/> checks.
    /// </summary>
    /// <param name="originalTree">Original syntax tree before formatting; caller guarantees non-null.</param>
    /// <param name="cancellationToken">Cancels tree parsing and trivia traversal.</param>
    /// <returns>Reusable baseline snapshot.</returns>
    public static Baseline CreateBaseline(SyntaxTree originalTree, CancellationToken cancellationToken)
    {
        CSharpParseOptions baseOptions = originalTree.Options as CSharpParseOptions ?? CSharpParseOptions.Default;
        CSharpParseOptions diagnoseOptions = baseOptions.WithDocumentationMode(DocumentationMode.Diagnose);

        // Perf: parse the original tree once per formatting run so multi-pass wraps do not re-parse it per pass.
        SyntaxTree diagnosedOriginal = CSharpSyntaxTree.ParseText(
            originalTree.GetText(cancellationToken),
            diagnoseOptions,
            originalTree.FilePath,
            cancellationToken);
        SyntaxNode origRoot = diagnosedOriginal.GetRoot(cancellationToken);

        Dictionary<string, int>? originalCounts = null;
        foreach (Diagnostic diagnostic in origRoot.GetDiagnostics())
        {
            originalCounts ??= new Dictionary<string, int>(StringComparer.Ordinal);
            originalCounts[diagnostic.Id] = originalCounts.TryGetValue(diagnostic.Id, out int count)
                ? count + 1
                : 1;
        }

        List<(int Kind, string Text)> origVerbatim = new();
        List<string> origLineCommentWords = new();
        List<string> origDocCommentWords = new();
        _CollectTrivia(origRoot, origVerbatim, origLineCommentWords, origDocCommentWords);

        return new Baseline(
            diagnoseOptions,
            origRoot,
            originalCounts,
            origVerbatim,
            origLineCommentWords,
            origDocCommentWords);
    }

    /// <summary>
    /// Verifies that <paramref name="candidateTree"/> satisfies all four fail-closed equivalence invariants against
    /// a precomputed <paramref name="baseline"/>.
    /// </summary>
    /// <param name="baseline">Baseline snapshot created from the original tree.</param>
    /// <param name="candidateTree">Candidate syntax tree after wrapping; caller guarantees non-null.</param>
    /// <param name="cancellationToken">Cancels tree parsing and traversal.</param>
    /// <returns><see langword="true"/> only when all four equivalence invariants hold.</returns>
    public static bool IsSafeCandidate(
        in Baseline baseline,
        SyntaxTree candidateTree,
        CancellationToken cancellationToken)
    {
        // Re-parse the candidate with DocumentationMode.Diagnose so CS1570/CS1587 XML-doc issues are never hidden.
        SyntaxTree diagnosedCandidate = CSharpSyntaxTree.ParseText(
            candidateTree.GetText(cancellationToken),
            baseline.DiagnoseOptions,
            candidateTree.FilePath,
            cancellationToken);
        SyntaxNode candRoot = diagnosedCandidate.GetRoot(cancellationToken);

        // 1. Reject if any parse error or XML-doc warning appears beyond what already existed in the baseline.
        if (!_DiagnosticsAreSubset(baseline.DiagnosticCounts, candRoot))
        {
            return false;
        }

        // 2. Exact token-stream identity proves zero literal, identifier, keyword, or operator mutation.
        if (!_TokensAreIdentical(baseline.Root, candRoot))
        {
            return false;
        }

        // 3. Full AST structural equivalence proves identical syntax binding and compiled CIL semantics.
        if (!SyntaxFactory.AreEquivalent(baseline.Root, candRoot, topLevel: false))
        {
            return false;
        }

        // 4. Conserve all directives, inactive #if blocks, block comments, and comment word sequences.
        return _TriviaMatchesBaseline(in baseline, candRoot);
    }

    /// <summary>
    /// Verifies that <paramref name="candidateTree"/> introduces zero parse or XML-documentation diagnostics under
    /// <see cref="DocumentationMode.Diagnose"/>, keeps every <see cref="SyntaxToken"/> and the full AST equivalent to
    /// <paramref name="originalTree"/>, and preserves all directives, disabled text, block comments, and comment words.
    /// </summary>
    /// <param name="originalTree">Original syntax tree before the edit; caller guarantees non-null.</param>
    /// <param name="candidateTree">Candidate syntax tree after the edit; caller guarantees non-null.</param>
    /// <param name="cancellationToken">Cancels tree parsing and traversal.</param>
    /// <returns><see langword="true"/> only when all four equivalence invariants hold.</returns>
    public static bool IsSafeTransformation(
        SyntaxTree originalTree,
        SyntaxTree candidateTree,
        CancellationToken cancellationToken)
    {
        Baseline baseline = CreateBaseline(originalTree, cancellationToken);
        return IsSafeCandidate(in baseline, candidateTree, cancellationToken);
    }

    /// <summary>
    /// Verifies that every parse or XML-doc diagnostic in <paramref name="candRoot"/> existed in
    /// <paramref name="originalCounts"/> without mutating the reusable baseline dictionary.
    /// </summary>
    /// <param name="originalCounts">Original diagnostic counts, or <see langword="null"/> when empty.</param>
    /// <param name="candRoot">Candidate diagnosed syntax root.</param>
    /// <returns><see langword="true"/> when no new diagnostic ID or increased count appears.</returns>
    private static bool _DiagnosticsAreSubset(Dictionary<string, int>? originalCounts, SyntaxNode candRoot)
    {
        Dictionary<string, int>? candidateCounts = null;
        foreach (Diagnostic diagnostic in candRoot.GetDiagnostics())
        {
            if (originalCounts is null || !originalCounts.TryGetValue(diagnostic.Id, out int allowed))
            {
                return false;
            }

            candidateCounts ??= new Dictionary<string, int>(StringComparer.Ordinal);
            int seen = candidateCounts.TryGetValue(diagnostic.Id, out int current)
                ? current + 1
                : 1;
            if (seen > allowed)
            {
                return false;
            }

            candidateCounts[diagnostic.Id] = seen;
        }

        return true;
    }

    /// <summary>Compares every non-trivia <see cref="SyntaxToken"/> in lockstep across both roots.</summary>
    /// <param name="origRoot">Original syntax root.</param>
    /// <param name="candRoot">Candidate syntax root.</param>
    /// <returns><see langword="true"/> when token count, kind, raw text, and value text all match.</returns>
    private static bool _TokensAreIdentical(SyntaxNode origRoot, SyntaxNode candRoot)
    {
        using IEnumerator<SyntaxToken> origEnum = origRoot.DescendantTokens(descendIntoTrivia: false).GetEnumerator();
        using IEnumerator<SyntaxToken> candEnum = candRoot.DescendantTokens(descendIntoTrivia: false).GetEnumerator();

        while (true)
        {
            bool hasOrig = origEnum.MoveNext();
            bool hasCand = candEnum.MoveNext();
            if (hasOrig != hasCand)
            {
                return false;
            }

            if (!hasOrig)
            {
                return true;
            }

            SyntaxToken origToken = origEnum.Current;
            SyntaxToken candToken = candEnum.Current;
            if (origToken.RawKind != candToken.RawKind
                || !string.Equals(origToken.Text, candToken.Text, StringComparison.Ordinal)
                || !string.Equals(origToken.ValueText, candToken.ValueText, StringComparison.Ordinal))
            {
                return false;
            }
        }
    }

    /// <summary>
    /// Verifies byte-identical directives/block comments and word-identical <c>//</c> and <c>///</c> comments against
    /// <paramref name="baseline"/>.
    /// </summary>
    /// <param name="baseline">Precomputed baseline trivia lists.</param>
    /// <param name="candRoot">Candidate syntax root.</param>
    /// <returns><see langword="true"/> when all non-whitespace trivia is conserved.</returns>
    private static bool _TriviaMatchesBaseline(in Baseline baseline, SyntaxNode candRoot)
    {
        List<(int Kind, string Text)> candVerbatim = new();
        List<string> candLineCommentWords = new();
        List<string> candDocCommentWords = new();
        _CollectTrivia(candRoot, candVerbatim, candLineCommentWords, candDocCommentWords);

        List<(int Kind, string Text)> origVerbatim = baseline.VerbatimTrivia;
        if (origVerbatim.Count != candVerbatim.Count)
        {
            return false;
        }

        for (int i = 0; i < origVerbatim.Count; i++)
        {
            if (origVerbatim[i].Kind != candVerbatim[i].Kind
                || !string.Equals(origVerbatim[i].Text, candVerbatim[i].Text, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return _StringListsEqual(baseline.LineCommentWords, candLineCommentWords)
            && _StringListsEqual(baseline.DocCommentWords, candDocCommentWords);
    }

    /// <summary>Extracts verbatim trivia and ordered comment words from one syntax root.</summary>
    /// <param name="root">Syntax root to walk.</param>
    /// <param name="verbatim">Receives directives, disabled text, and block comments.</param>
    /// <param name="lineCommentWords">Receives ordered whitespace-delimited words from <c>//</c> comments.</param>
    /// <param name="docCommentWords">Receives ordered whitespace-delimited words from <c>///</c> comments.</param>
    private static void _CollectTrivia(
        SyntaxNode root,
        List<(int Kind, string Text)> verbatim,
        List<string> lineCommentWords,
        List<string> docCommentWords)
    {
        foreach (SyntaxTrivia trivia in root.DescendantTrivia(descendIntoTrivia: false))
        {
            SyntaxKind kind = trivia.Kind();
            if (trivia.IsDirective
                || kind == SyntaxKind.DisabledTextTrivia
                || kind == SyntaxKind.MultiLineCommentTrivia
                || kind == SyntaxKind.MultiLineDocumentationCommentTrivia)
            {
                verbatim.Add((trivia.RawKind, trivia.ToFullString()));
                continue;
            }

            if (kind == SyntaxKind.SingleLineCommentTrivia)
            {
                string full = trivia.ToFullString();
                string payload = full.Length >= 2 && full[0] == '/' && full[1] == '/'
                    ? full.Substring(2)
                    : full;
                _AppendWords(payload, lineCommentWords);
                continue;
            }

            if (kind == SyntaxKind.SingleLineDocumentationCommentTrivia)
            {
                _AppendDocCommentWords(trivia.ToFullString(), docCommentWords);
            }
        }
    }

    /// <summary>
    /// Strips per-line <c>///</c> exterior prefixes from an XML doc block and appends its ordered words.
    /// </summary>
    /// <param name="rawDocBlock">
    /// Full string of a <see cref="SyntaxKind.SingleLineDocumentationCommentTrivia"/>.
    /// </param>
    /// <param name="target">Receives ordered non-whitespace words and markup tokens.</param>
    private static void _AppendDocCommentWords(string rawDocBlock, List<string> target)
    {
        int index = 0;
        while (index < rawDocBlock.Length)
        {
            int lineStart = index;
            while (index < rawDocBlock.Length && rawDocBlock[index] != '\r' && rawDocBlock[index] != '\n')
            {
                index++;
            }

            int lineEnd = index;
            if (index < rawDocBlock.Length)
            {
                if (rawDocBlock[index] == '\r' && index + 1 < rawDocBlock.Length && rawDocBlock[index + 1] == '\n')
                {
                    index += 2;
                }
                else
                {
                    index++;
                }
            }

            int contentStart = lineStart;
            while (contentStart < lineEnd && (rawDocBlock[contentStart] == ' ' || rawDocBlock[contentStart] == '\t'))
            {
                contentStart++;
            }

            if (contentStart + 2 < lineEnd
                && rawDocBlock[contentStart] == '/'
                && rawDocBlock[contentStart + 1] == '/'
                && rawDocBlock[contentStart + 2] == '/')
            {
                contentStart += 3;
            }

            _AppendWordsSlice(rawDocBlock, contentStart, lineEnd, target);
        }
    }

    /// <summary>
    /// Appends whitespace-separated non-empty words from <paramref name="text"/> to <paramref name="target"/>.
    /// </summary>
    /// <param name="text">Comment text payload.</param>
    /// <param name="target">Word list to append to.</param>
    private static void _AppendWords(string text, List<string> target) =>
        _AppendWordsSlice(text, 0, text.Length, target);

    /// <summary>Appends whitespace-separated words within [<paramref name="start"/>, <paramref name="end"/>).</summary>
    /// <param name="text">Backing string.</param>
    /// <param name="start">Inclusive slice start.</param>
    /// <param name="end">Exclusive slice end.</param>
    /// <param name="target">Word list to append to.</param>
    private static void _AppendWordsSlice(string text, int start, int end, List<string> target)
    {
        int i = start;
        while (i < end)
        {
            while (i < end && char.IsWhiteSpace(text[i]))
            {
                i++;
            }

            int wordStart = i;
            while (i < end && !char.IsWhiteSpace(text[i]))
            {
                i++;
            }

            if (i > wordStart)
            {
                target.Add(text.Substring(wordStart, i - wordStart));
            }
        }
    }

    /// <summary>Compares two string lists for ordinal element-by-element equality.</summary>
    /// <param name="left">First list.</param>
    /// <param name="right">Second list.</param>
    /// <returns><see langword="true"/> when both lists have identical counts and ordinal items.</returns>
    private static bool _StringListsEqual(List<string> left, List<string> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (int i = 0; i < left.Count; i++)
        {
            if (!string.Equals(left[i], right[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    #endregion
}
