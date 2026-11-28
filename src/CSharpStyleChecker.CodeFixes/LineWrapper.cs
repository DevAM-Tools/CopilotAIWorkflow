// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace CSharpStyleChecker.CodeFixes;

/// <summary>
/// Coordinates multi-pass <c>CSC001</c> line wrapping for single lines and whole documents while enforcing fail-closed
/// AST, token, XML-doc, trivia, and strict-progress invariants. Stateless and thread-safe.
/// </summary>
/// <seealso cref="PostWrapValidator"/>
/// <seealso cref="CodeLineWrapper"/>
/// <seealso cref="CommentLineWrapper"/>
internal static class LineWrapper
{
    #region Pass limits and entry points

    // TUNE: defensive ceiling above strict per-pass visible-length reduction; a 3,500-char chain wraps in <32 passes.
    private const int _MaxDocumentPasses = 32;

    /// <summary>
    /// Wraps one overlong line (and any still-overlong continuation lines it produces) until every resulting line is
    /// within <paramref name="maxLength"/> or cannot shrink further.
    /// </summary>
    /// <param name="tree">Original syntax tree; caller guarantees non-null.</param>
    /// <param name="text">Original source text matching <paramref name="tree"/>; caller guarantees non-null.</param>
    /// <param name="lineIndex">Zero-based line index reported by <c>CSC001</c>.</param>
    /// <param name="maxLength">Positive maximum visible line length.</param>
    /// <param name="cancellationToken">Cancels wrapping and validation.</param>
    /// <param name="updatedText">Receives the validated replacement text when <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when at least one validated wrap was applied.</returns>
    public static bool TryWrapSingleLineMultiPass(
        SyntaxTree tree,
        SourceText text,
        int lineIndex,
        int maxLength,
        CancellationToken cancellationToken,
        out SourceText updatedText)
    {
        updatedText = text;
        if (lineIndex < 0 || lineIndex >= text.Lines.Count)
        {
            return false;
        }

        SyntaxNode originalRoot = tree.GetRoot(cancellationToken);
        if (!PostWrapValidator.CanAttemptFormatting(originalRoot))
        {
            return false;
        }

        SyntaxTree currentTree = tree;
        SourceText currentText = text;
        int windowStart = lineIndex;
        int windowEnd = lineIndex;
        bool anyChange = false;
        PostWrapValidator.Baseline? baseline = null;

        for (int pass = 0; pass < _MaxDocumentPasses; pass++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SyntaxNode root = currentTree.GetRoot(cancellationToken);
            string newline = LineLengthConfig.DetectNewLine(currentText, windowStart);
            LineMaskState state = LineLengthConfig.AdvanceStateBeforeLine(currentText, windowStart);
            bool changedInPass = false;

            for (int currentLine = windowStart;
                currentLine <= windowEnd && currentLine < currentText.Lines.Count;
                currentLine++)
            {
                TextLine line = currentText.Lines[currentLine];
                LineMaskState stateBefore = state;
                int visible = LineMasking.MeasureVisibleLength(currentText, line, ref state);
                if (visible <= maxLength)
                {
                    continue;
                }

                if (_TryWrapLineOnce(
                    root,
                    currentText,
                    line,
                    stateBefore,
                    visible,
                    maxLength,
                    newline,
                    cancellationToken,
                    out TextChange change,
                    out int addedLines))
                {
                    baseline ??= PostWrapValidator.CreateBaseline(tree, cancellationToken);
                    PostWrapValidator.Baseline activeBaseline = baseline.Value;
                    SourceText candidateText = currentText.WithChanges(change);
                    SyntaxTree candidateTree = currentTree.WithChangedText(candidateText);
                    if (!PostWrapValidator.IsSafeCandidate(in activeBaseline, candidateTree, cancellationToken))
                    {
                        continue;
                    }

                    currentText = candidateText;
                    currentTree = candidateTree;
                    windowEnd += addedLines;
                    changedInPass = true;
                    anyChange = true;
                    break;
                }
            }

            if (!changedInPass)
            {
                break;
            }
        }

        if (!anyChange)
        {
            return false;
        }

        updatedText = currentText;
        return true;
    }

    /// <summary>
    /// Wraps all wrappable overlong lines in <paramref name="text"/> across iterative passes until convergence.
    /// </summary>
    /// <param name="tree">Original syntax tree; caller guarantees non-null.</param>
    /// <param name="text">Original source text matching <paramref name="tree"/>; caller guarantees non-null.</param>
    /// <param name="maxLength">Positive maximum visible line length.</param>
    /// <param name="cancellationToken">Cancels wrapping and validation.</param>
    /// <param name="updatedText">Receives the validated replacement text when <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when at least one validated wrap was applied.</returns>
    public static bool TryWrapDocument(
        SyntaxTree tree,
        SourceText text,
        int maxLength,
        CancellationToken cancellationToken,
        out SourceText updatedText)
    {
        updatedText = text;
        SyntaxNode originalRoot = tree.GetRoot(cancellationToken);
        if (!PostWrapValidator.CanAttemptFormatting(originalRoot))
        {
            return false;
        }

        SyntaxTree currentTree = tree;
        SourceText currentText = text;
        bool anyChange = false;
        PostWrapValidator.Baseline? baseline = null;

        for (int pass = 0; pass < _MaxDocumentPasses; pass++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SyntaxNode root = currentTree.GetRoot(cancellationToken);
            List<TextChange> changes = new();
            LineMaskState state = default;

            for (int lineIndex = 0; lineIndex < currentText.Lines.Count; lineIndex++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                TextLine line = currentText.Lines[lineIndex];
                LineMaskState stateBefore = state;
                int visible = LineMasking.MeasureVisibleLength(currentText, line, ref state);
                if (visible <= maxLength)
                {
                    continue;
                }

                string newline = LineLengthConfig.DetectNewLine(currentText, lineIndex);
                if (_TryWrapLineOnce(
                    root,
                    currentText,
                    line,
                    stateBefore,
                    visible,
                    maxLength,
                    newline,
                    cancellationToken,
                    out TextChange change,
                    out _))
                {
                    changes.Add(change);
                }
            }

            if (changes.Count == 0)
            {
                break;
            }

            baseline ??= PostWrapValidator.CreateBaseline(tree, cancellationToken);
            PostWrapValidator.Baseline activeBaseline = baseline.Value;
            SourceText candidateText = currentText.WithChanges(changes);
            SyntaxTree candidateTree = currentTree.WithChangedText(candidateText);
            if (!PostWrapValidator.IsSafeCandidate(in activeBaseline, candidateTree, cancellationToken))
            {
                // Fall back to line-by-line validated changes if a multi-line batch hits an unexpected edge case.
                if (!_TryApplySingleValidatedChange(
                    in activeBaseline,
                    currentTree,
                    currentText,
                    changes,
                    cancellationToken,
                    out SyntaxTree fallbackTree,
                    out SourceText fallbackText))
                {
                    break;
                }

                currentTree = fallbackTree;
                currentText = fallbackText;
                anyChange = true;
                continue;
            }

            currentText = candidateText;
            currentTree = candidateTree;
            anyChange = true;
        }

        if (!anyChange)
        {
            return false;
        }

        updatedText = currentText;
        return true;
    }

    #endregion

    #region Single-line safety gates and dispatch

    /// <summary>Applies pre-line safety filters and dispatches to comment or code wrapping.</summary>
    /// <param name="root">Current syntax root.</param>
    /// <param name="text">Current source text.</param>
    /// <param name="line">Overlong line to wrap.</param>
    /// <param name="stateBefore">Line-masking state entering <paramref name="line"/>.</param>
    /// <param name="currentVisible">Measured visible length of <paramref name="line"/>.</param>
    /// <param name="maxLength">Configured maximum visible length.</param>
    /// <param name="newline">File line-ending sequence.</param>
    /// <param name="cancellationToken">Cancels token search.</param>
    /// <param name="change">Receives the single-line text change on success.</param>
    /// <param name="addedLines">Receives inserted line count on success.</param>
    /// <returns><see langword="true"/> when a candidate replacement was produced.</returns>
    private static bool _TryWrapLineOnce(
        SyntaxNode root,
        SourceText text,
        TextLine line,
        LineMaskState stateBefore,
        int currentVisible,
        int maxLength,
        string newline,
        CancellationToken cancellationToken,
        out TextChange change,
        out int addedLines)
    {
        change = default;
        addedLines = 0;

        // Never touch lines starting inside a multi-line comment or literal, or inside unparsed inactive #if blocks.
        if (stateBefore.InBlockComment
            || stateBefore.OpenString != LineStringKind.None
            || PostWrapValidator.IntersectsDisabledText(root, line.Span))
        {
            return false;
        }

        string rawLine = text.ToString(line.Span);
        string leadingIndent = _ExtractLeadingWhitespace(rawLine);
        int trimmedIndex = leadingIndent.Length;
        if (trimmedIndex >= rawLine.Length || rawLine[trimmedIndex] == '#')
        {
            return false;
        }

        if (_StartsWithSlashSlash(rawLine, trimmedIndex))
        {
            return CommentLineWrapper.TryWrapStandaloneComment(
                rawLine,
                line.Span,
                leadingIndent,
                stateBefore,
                currentVisible,
                maxLength,
                newline,
                out change,
                out addedLines);
        }

        string continuationIndent = leadingIndent + "    ";
        return CodeLineWrapper.TryWrapCodeLine(
            root,
            rawLine,
            line,
            stateBefore,
            currentVisible,
            leadingIndent,
            continuationIndent,
            maxLength,
            newline,
            cancellationToken,
            out change,
            out addedLines);
    }

    /// <summary>
    /// Applies the first individually validated change from <paramref name="changes"/> when a batch fails validation.
    /// </summary>
    /// <param name="baseline">Precomputed baseline snapshot for the original syntax tree.</param>
    /// <param name="currentTree">Current validated syntax tree.</param>
    /// <param name="currentText">Current validated source text.</param>
    /// <param name="changes">Candidate changes from one pass.</param>
    /// <param name="cancellationToken">Cancels validation.</param>
    /// <param name="nextTree">Receives the updated syntax tree on success.</param>
    /// <param name="nextText">Receives the updated source text on success.</param>
    /// <returns><see langword="true"/> when one change passed <see cref="PostWrapValidator"/>.</returns>
    private static bool _TryApplySingleValidatedChange(
        in PostWrapValidator.Baseline baseline,
        SyntaxTree currentTree,
        SourceText currentText,
        List<TextChange> changes,
        CancellationToken cancellationToken,
        out SyntaxTree nextTree,
        out SourceText nextText)
    {
        nextTree = currentTree;
        nextText = currentText;

        for (int i = 0; i < changes.Count; i++)
        {
            SourceText candidateText = currentText.WithChanges(changes[i]);
            SyntaxTree candidateTree = currentTree.WithChangedText(candidateText);
            if (PostWrapValidator.IsSafeCandidate(in baseline, candidateTree, cancellationToken))
            {
                nextTree = candidateTree;
                nextText = candidateText;
                return true;
            }
        }

        return false;
    }

    /// <summary>Extracts leading spaces and tabs from <paramref name="rawLine"/>.</summary>
    /// <param name="rawLine">Raw line text.</param>
    /// <returns>Leading horizontal whitespace prefix.</returns>
    private static string _ExtractLeadingWhitespace(string rawLine)
    {
        int index = 0;
        while (index < rawLine.Length && (rawLine[index] == ' ' || rawLine[index] == '\t'))
        {
            index++;
        }

        return index == 0
            ? string.Empty
            : rawLine.Substring(0, index);
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="rawLine"/> begins with <c>//</c> at
    /// <paramref name="startIndex"/>.
    /// </summary>
    /// <param name="rawLine">Raw line text.</param>
    /// <param name="startIndex">First non-whitespace index.</param>
    /// <returns><see langword="true"/> for <c>//</c> or <c>///</c> lines.</returns>
    private static bool _StartsWithSlashSlash(string rawLine, int startIndex) =>
        startIndex + 1 < rawLine.Length && rawLine[startIndex] == '/' && rawLine[startIndex + 1] == '/';

    #endregion
}
