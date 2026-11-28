// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace CSharpStyleChecker.CodeFixes;

/// <summary>
/// Finds safe syntactic break points on one overlong C# code line while preserving trivia, literal interiors, and
/// single-exit-per-line (<c>CSC006</c>) invariants. Stateless and thread-safe.
/// </summary>
/// <seealso cref="LineWrapper"/>
/// <seealso cref="PostWrapValidator"/>
internal static class CodeLineWrapper
{
    #region Code-line wrapping dispatch

    /// <summary>
    /// Attempts one syntactic wrap on <paramref name="line"/> that strictly reduces maximum visible length.
    /// </summary>
    /// <param name="root">Syntax tree root; caller guarantees non-null.</param>
    /// <param name="rawLine">Raw text of <paramref name="line"/> without trailing line break.</param>
    /// <param name="line">Line descriptor in the source text.</param>
    /// <param name="stateBefore">Line-masking state entering <paramref name="line"/>.</param>
    /// <param name="currentVisible">Measured visible length of <paramref name="line"/>.</param>
    /// <param name="leadingIndent">Leading horizontal whitespace of <paramref name="line"/>.</param>
    /// <param name="continuationIndent">
    /// Indentation for continuation lines (<paramref name="leadingIndent"/> plus four spaces).
    /// </param>
    /// <param name="maxLength">Configured maximum visible line length.</param>
    /// <param name="newline">File line-ending sequence.</param>
    /// <param name="cancellationToken">Cancels token collection.</param>
    /// <param name="change">Receives the replacement <see cref="TextChange"/> when <see langword="true"/>.</param>
    /// <param name="addedLines">Receives the number of newly inserted line breaks when <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when a strictly shorter syntactic wrap was built.</returns>
    public static bool TryWrapCodeLine(
        SyntaxNode root,
        string rawLine,
        TextLine line,
        LineMaskState stateBefore,
        int currentVisible,
        string leadingIndent,
        string continuationIndent,
        int maxLength,
        string newline,
        CancellationToken cancellationToken,
        out TextChange change,
        out int addedLines)
    {
        change = default;
        addedLines = 0;

        // Atomic multi-point wraps keep ?:, Allman switch, and completion ?? / ??= compliant with CSC006.
        if (_TryWrapConditionalExpression(
                root,
                rawLine,
                line,
                stateBefore,
                currentVisible,
                continuationIndent,
                newline,
                out change,
                out addedLines)
            || _TryWrapSwitchExpression(
                root,
                rawLine,
                line,
                stateBefore,
                currentVisible,
                leadingIndent,
                continuationIndent,
                newline,
                out change,
                out addedLines)
            || _TryWrapCoalesceCompletion(
                root,
                rawLine,
                line,
                stateBefore,
                currentVisible,
                continuationIndent,
                newline,
                out change,
                out addedLines))
        {
            return true;
        }

        // Collect safe single-split positions outside string/char/interpolated spans and pick best progress.
        List<int> splitOffsets = _CollectCandidateSplitOffsets(root, line, cancellationToken);
        string? bestFit = null;
        int bestFitFirstVisible = -1;
        string? bestFallback = null;
        int bestFallbackFirstVisible = int.MaxValue;

        for (int i = 0; i < splitOffsets.Count; i++)
        {
            if (!_TryBuildSplit(
                rawLine,
                splitOffsets[i],
                stateBefore,
                currentVisible,
                continuationIndent,
                newline,
                out string candidate,
                out int firstLineVisible))
            {
                continue;
            }

            if (firstLineVisible <= maxLength)
            {
                if (firstLineVisible > bestFitFirstVisible)
                {
                    bestFit = candidate;
                    bestFitFirstVisible = firstLineVisible;
                }
            }
            else if (firstLineVisible < bestFallbackFirstVisible)
            {
                bestFallback = candidate;
                bestFallbackFirstVisible = firstLineVisible;
            }
        }

        string? chosen = bestFit ?? bestFallback;
        if (chosen is null)
        {
            return false;
        }

        change = new TextChange(line.Span, chosen);
        addedLines = 1;
        return true;
    }

    #endregion

    #region Atomic ?: and switch-expression wrapping

    /// <summary>
    /// Wraps a single-line <see cref="ConditionalExpressionSyntax"/> by breaking before both <c>?</c> and <c>:</c> in
    /// one replacement so each arm occupies its own line.
    /// </summary>
    /// <param name="root">Syntax tree root.</param>
    /// <param name="rawLine">Raw line text.</param>
    /// <param name="line">Line span in source text.</param>
    /// <param name="stateBefore">Mask state entering the line.</param>
    /// <param name="currentVisible">Visible length of the original line.</param>
    /// <param name="continuationIndent">Continuation indentation.</param>
    /// <param name="newline">Line-ending sequence.</param>
    /// <param name="change">Receives the text change on success.</param>
    /// <param name="addedLines">Receives inserted line count on success.</param>
    /// <returns><see langword="true"/> when a conditional expression on the line was wrapped.</returns>
    private static bool _TryWrapConditionalExpression(
        SyntaxNode root,
        string rawLine,
        TextLine line,
        LineMaskState stateBefore,
        int currentVisible,
        string continuationIndent,
        string newline,
        out TextChange change,
        out int addedLines)
    {
        change = default;
        addedLines = 0;

        // Collect every conditional operator pair on the line so nested a ? b : c ? d : e wraps atomically.
        List<(int Offset, string Indent)> breaks = new();
        foreach (SyntaxNode node in root.DescendantNodes(line.Span))
        {
            if (node is not ConditionalExpressionSyntax conditional)
            {
                continue;
            }

            TextSpan questionSpan = conditional.QuestionToken.Span;
            TextSpan colonSpan = conditional.ColonToken.Span;
            if (!line.Span.Contains(questionSpan)
                || !line.Span.Contains(colonSpan)
                || _IsInsideInterpolatedString(conditional))
            {
                continue;
            }

            int questionOffset = questionSpan.Start - line.Start;
            int colonOffset = colonSpan.Start - line.Start;
            if (!_HasNonWhitespaceBefore(rawLine, questionOffset))
            {
                continue;
            }

            breaks.Add((questionOffset, continuationIndent));
            breaks.Add((colonOffset, continuationIndent));
        }

        if (breaks.Count == 0)
        {
            return false;
        }

        breaks.Sort(static (left, right) => left.Offset.CompareTo(right.Offset));
        string candidate = _ApplyRightToLeftBreaks(rawLine, breaks, newline);
        if (LineLengthConfig.MeasureMaxVisibleLength(candidate, stateBefore) < currentVisible)
        {
            change = new TextChange(line.Span, candidate);
            addedLines = breaks.Count;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Wraps a single-line <see cref="SwitchExpressionSyntax"/> with Allman braces and one arm per line.
    /// </summary>
    /// <param name="root">Syntax tree root.</param>
    /// <param name="rawLine">Raw line text.</param>
    /// <param name="line">Line span in source text.</param>
    /// <param name="stateBefore">Mask state entering the line.</param>
    /// <param name="currentVisible">Visible length of the original line.</param>
    /// <param name="leadingIndent">Leading indentation of the statement line.</param>
    /// <param name="continuationIndent">Indentation for arm lines.</param>
    /// <param name="newline">Line-ending sequence.</param>
    /// <param name="change">Receives the text change on success.</param>
    /// <param name="addedLines">Receives inserted line count on success.</param>
    /// <returns><see langword="true"/> when a switch expression on the line was wrapped.</returns>
    private static bool _TryWrapSwitchExpression(
        SyntaxNode root,
        string rawLine,
        TextLine line,
        LineMaskState stateBefore,
        int currentVisible,
        string leadingIndent,
        string continuationIndent,
        string newline,
        out TextChange change,
        out int addedLines)
    {
        change = default;
        addedLines = 0;

        foreach (SyntaxNode node in root.DescendantNodes(line.Span))
        {
            if (node is not SwitchExpressionSyntax switchExpression
                || switchExpression.Arms.Count == 0
                || _IsInsideInterpolatedString(switchExpression))
            {
                continue;
            }

            TextSpan openSpan = switchExpression.OpenBraceToken.Span;
            TextSpan closeSpan = switchExpression.CloseBraceToken.Span;
            if (!line.Span.Contains(openSpan) || !line.Span.Contains(closeSpan))
            {
                continue;
            }

            List<(int Offset, string Indent)> breaks = new();
            int openOffset = openSpan.Start - line.Start;
            if (_HasNonWhitespaceBefore(rawLine, openOffset))
            {
                breaks.Add((openOffset, leadingIndent));
            }

            breaks.Add((openSpan.End - line.Start, continuationIndent));
            foreach (SyntaxToken separator in switchExpression.Arms.GetSeparators())
            {
                if (line.Span.Contains(separator.Span))
                {
                    int afterComma = separator.Span.End - line.Start;
                    if (afterComma < closeSpan.Start - line.Start
                        && _HasNonWhitespaceBetween(rawLine, afterComma, closeSpan.Start - line.Start))
                    {
                        breaks.Add((afterComma, continuationIndent));
                    }
                }
            }

            breaks.Add((closeSpan.Start - line.Start, leadingIndent));

            string candidate = _ApplyRightToLeftBreaks(rawLine, breaks, newline);
            if (LineLengthConfig.MeasureMaxVisibleLength(candidate, stateBefore) < currentVisible)
            {
                change = new TextChange(line.Span, candidate);
                addedLines = breaks.Count;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Wraps callable completion <c>??</c> and <c>??=</c> operators onto separate arm lines before inner argument or
    /// operator splits so <c>CSC006</c> never sees two completion arms on one line.
    /// </summary>
    /// <param name="root">Syntax tree root.</param>
    /// <param name="rawLine">Raw line text.</param>
    /// <param name="line">Line span in source text.</param>
    /// <param name="stateBefore">Mask state entering the line.</param>
    /// <param name="currentVisible">Visible length of the original line.</param>
    /// <param name="continuationIndent">Continuation indentation.</param>
    /// <param name="newline">Line-ending sequence.</param>
    /// <param name="change">Receives the text change on success.</param>
    /// <param name="addedLines">Receives inserted line count on success.</param>
    /// <returns>
    /// <see langword="true"/> when at least one completion coalesce operator on the line was wrapped.
    /// </returns>
    private static bool _TryWrapCoalesceCompletion(
        SyntaxNode root,
        string rawLine,
        TextLine line,
        LineMaskState stateBefore,
        int currentVisible,
        string continuationIndent,
        string newline,
        out TextChange change,
        out int addedLines)
    {
        change = default;
        addedLines = 0;

        // Collect all completion-level ?? and ??= operators on the line so chained arms separate atomically.
        List<(int Offset, string Indent)> breaks = new();
        foreach (SyntaxNode node in root.DescendantNodes(line.Span))
        {
            if (node is BinaryExpressionSyntax coalesce
                && coalesce.IsKind(SyntaxKind.CoalesceExpression)
                && line.Span.Contains(coalesce.OperatorToken.Span)
                && !_IsInsideInterpolatedString(coalesce)
                && _IsCallableCompletionExpression(coalesce))
            {
                int beforeOperator = coalesce.OperatorToken.Span.Start - line.Start;
                if (_HasNonWhitespaceBefore(rawLine, beforeOperator))
                {
                    breaks.Add((beforeOperator, continuationIndent));
                }
            }
            else if (node is AssignmentExpressionSyntax coalesceAssign
                && coalesceAssign.IsKind(SyntaxKind.CoalesceAssignmentExpression)
                && line.Span.Contains(coalesceAssign.OperatorToken.Span)
                && !_IsInsideInterpolatedString(coalesceAssign)
                && _IsCallableCompletionExpression(coalesceAssign))
            {
                int afterOperator = coalesceAssign.OperatorToken.Span.End - line.Start;
                if (_HasNonWhitespaceBetween(rawLine, afterOperator, rawLine.Length))
                {
                    breaks.Add((afterOperator, continuationIndent));
                }
            }
        }

        if (breaks.Count == 0)
        {
            return false;
        }

        breaks.Sort(static (left, right) => left.Offset.CompareTo(right.Offset));
        string candidate = _ApplyRightToLeftBreaks(rawLine, breaks, newline);
        if (LineLengthConfig.MeasureMaxVisibleLength(candidate, stateBefore) < currentVisible)
        {
            change = new TextChange(line.Span, candidate);
            addedLines = breaks.Count;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Mirrors <c>ExitPoints.CompletionWalker</c>: returns <see langword="true"/> when <paramref name="expression"/>
    /// is a completion arm of a <c>return</c> statement or non-lambda expression body.
    /// </summary>
    /// <param name="expression">Candidate coalesce expression.</param>
    /// <returns><see langword="true"/> when <c>CSC006</c> counts the arms of <paramref name="expression"/>.</returns>
    private static bool _IsCallableCompletionExpression(ExpressionSyntax expression)
    {
        SyntaxNode? current = expression;
        while (current is not null)
        {
            SyntaxNode? parent = current.Parent;
            if (parent is ReturnStatementSyntax returnStatement)
            {
                return returnStatement.Expression == current;
            }

            if (parent is ArrowExpressionClauseSyntax arrow)
            {
                return arrow.Expression == current && arrow.Parent is not LambdaExpressionSyntax;
            }

            if (parent is ConditionalExpressionSyntax conditional
                && (conditional.WhenTrue == current || conditional.WhenFalse == current))
            {
                current = conditional;
                continue;
            }

            if (parent is SwitchExpressionArmSyntax arm
                && arm.Expression == current
                && arm.Parent is SwitchExpressionSyntax switchExpression)
            {
                current = switchExpression;
                continue;
            }

            if ((parent is BinaryExpressionSyntax bin && bin.IsKind(SyntaxKind.CoalesceExpression))
                || (parent is AssignmentExpressionSyntax assign
                    && assign.IsKind(SyntaxKind.CoalesceAssignmentExpression)))
            {
                current = parent;
                continue;
            }

            return false;
        }

        return false;
    }

    #endregion

    #region Token candidate collection and split builder

    /// <summary>Collects safe syntactic split character offsets relative to <paramref name="line"/>.</summary>
    /// <param name="root">Syntax tree root.</param>
    /// <param name="line">Target line span.</param>
    /// <param name="cancellationToken">Cancels token traversal.</param>
    /// <returns>Ordered list of character offsets inside <paramref name="line"/>.</returns>
    private static List<int> _CollectCandidateSplitOffsets(
        SyntaxNode root,
        TextLine line,
        CancellationToken cancellationToken)
    {
        List<int> offsets = new();
        if (line.Span.IsEmpty)
        {
            return offsets;
        }

        SyntaxToken token = root.FindToken(line.Start);
        while (token.RawKind != 0 && token.SpanStart < line.End)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (token.Span.End <= line.Start)
            {
                token = token.GetNextToken();
                continue;
            }

            if (line.Span.Contains(token.Span)
                && !_IsLiteralToken(token.Kind())
                && !_IsInsideInterpolatedString(token.Parent))
            {
                _TryAddTokenCandidate(token, line, offsets);
            }

            token = token.GetNextToken();
        }

        return offsets;
    }

    /// <summary>
    /// Evaluates one <see cref="SyntaxToken"/> and appends its split offset when it is a safe break point.
    /// </summary>
    /// <param name="token">Token wholly inside <paramref name="line"/>.</param>
    /// <param name="line">Containing line.</param>
    /// <param name="offsets">Candidate offset list.</param>
    private static void _TryAddTokenCandidate(SyntaxToken token, TextLine line, List<int> offsets)
    {
        SyntaxNode? parent = token.Parent;
        if (parent is null)
        {
            return;
        }

        SyntaxKind kind = token.Kind();

        // Break BEFORE token: member/conditional access (excluding '.' inside '?.'), binary operators, ':', and where.
        if ((kind == SyntaxKind.DotToken && parent is MemberAccessExpressionSyntax)
            || (kind == SyntaxKind.QuestionToken && parent is ConditionalAccessExpressionSyntax)
            || (parent is BinaryExpressionSyntax binary && binary.OperatorToken == token)
            || (kind == SyntaxKind.ColonToken
                && (parent is BaseListSyntax || parent is ConditionalExpressionSyntax))
            || (kind == SyntaxKind.WhereKeyword && parent is TypeParameterConstraintClauseSyntax))
        {
            offsets.Add(token.SpanStart - line.Start);
            return;
        }

        // Break AFTER token: commas, non-empty '(' or '[', assignment operators, '=>', and non-void 'return'.
        if (kind == SyntaxKind.CommaToken && _IsWrappableCommaParent(parent))
        {
            offsets.Add(token.Span.End - line.Start);
            return;
        }

        if ((kind == SyntaxKind.OpenParenToken && _IsNonEmptyParenList(parent))
            || (kind == SyntaxKind.OpenBracketToken && _IsNonEmptyBracketList(parent)))
        {
            offsets.Add(token.Span.End - line.Start);
            return;
        }

        if ((parent is AssignmentExpressionSyntax assignment && assignment.OperatorToken == token)
            || (kind == SyntaxKind.EqualsToken
                && (parent is EqualsValueClauseSyntax || parent is NameEqualsSyntax))
            || (kind == SyntaxKind.EqualsGreaterThanToken
                && (parent is ArrowExpressionClauseSyntax
                    || parent is LambdaExpressionSyntax
                    || parent is SwitchExpressionArmSyntax))
            || (kind == SyntaxKind.ReturnKeyword
                && ((parent is ReturnStatementSyntax returnStatement && returnStatement.Expression is not null)
                    || (parent is YieldStatementSyntax yieldStatement && yieldStatement.Expression is not null))))
        {
            offsets.Add(token.Span.End - line.Start);
        }
    }

    /// <summary>
    /// Returns <see langword="true"/> when a comma inside <paramref name="parent"/> separates list elements.
    /// </summary>
    /// <param name="parent">Parent syntax node of a comma token.</param>
    /// <returns>
    /// <see langword="true"/> for supported argument, parameter, type, tuple, base, constraint, and collection lists.
    /// </returns>
    private static bool _IsWrappableCommaParent(SyntaxNode parent) =>
        parent is ArgumentListSyntax
        || parent is BracketedArgumentListSyntax
        || parent is ParameterListSyntax
        || parent is BracketedParameterListSyntax
        || parent is AttributeArgumentListSyntax
        || parent is TupleExpressionSyntax
        || parent is TupleTypeSyntax
        || parent is TypeArgumentListSyntax
        || parent is TypeParameterListSyntax
        || parent is InitializerExpressionSyntax
        || parent is CollectionExpressionSyntax
        || parent is BaseListSyntax
        || parent is TypeParameterConstraintClauseSyntax
        || parent is AnonymousObjectCreationExpressionSyntax;

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="parent"/> is a parenthesized list with at least one item.
    /// </summary>
    /// <param name="parent">Parent syntax node of an open parenthesis token.</param>
    /// <returns><see langword="true"/> only when breaking after <c>(</c> does not strand an empty <c>()</c>.</returns>
    private static bool _IsNonEmptyParenList(SyntaxNode parent) =>
        (parent is ArgumentListSyntax args && args.Arguments.Count > 0)
        || (parent is ParameterListSyntax parameters && parameters.Parameters.Count > 0)
        || (parent is AttributeArgumentListSyntax attrArgs && attrArgs.Arguments.Count > 0)
        || (parent is TupleExpressionSyntax tuple && tuple.Arguments.Count > 0);

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="parent"/> is a bracketed list or collection expression
    /// with at least one element.
    /// </summary>
    /// <param name="parent">Parent syntax node of an open bracket token.</param>
    /// <returns><see langword="true"/> only when breaking after <c>[</c> does not strand an empty <c>[]</c>.</returns>
    private static bool _IsNonEmptyBracketList(SyntaxNode parent) =>
        (parent is CollectionExpressionSyntax collection && collection.Elements.Count > 0)
        || (parent is BracketedArgumentListSyntax bracketArgs && bracketArgs.Arguments.Count > 0)
        || (parent is BracketedParameterListSyntax bracketParams && bracketParams.Parameters.Count > 0);

    /// <summary>
    /// Checks whether <paramref name="kind"/> is a string, character, or interpolated-string literal token.
    /// </summary>
    /// <param name="kind">Token syntax kind.</param>
    /// <returns><see langword="true"/> for literal tokens that must never be split internally.</returns>
    private static bool _IsLiteralToken(SyntaxKind kind) =>
        kind == SyntaxKind.StringLiteralToken
        || kind == SyntaxKind.SingleLineRawStringLiteralToken
        || kind == SyntaxKind.MultiLineRawStringLiteralToken
        || kind == SyntaxKind.Utf8StringLiteralToken
        || kind == SyntaxKind.Utf8SingleLineRawStringLiteralToken
        || kind == SyntaxKind.Utf8MultiLineRawStringLiteralToken
        || kind == SyntaxKind.CharacterLiteralToken
        || kind == SyntaxKind.InterpolatedStringTextToken
        || kind == SyntaxKind.InterpolatedStringStartToken
        || kind == SyntaxKind.InterpolatedVerbatimStringStartToken
        || kind == SyntaxKind.InterpolatedSingleLineRawStringStartToken
        || kind == SyntaxKind.InterpolatedMultiLineRawStringStartToken
        || kind == SyntaxKind.InterpolatedStringEndToken
        || kind == SyntaxKind.InterpolatedRawStringEndToken;

    /// <summary>
    /// Walks all ancestors up to the tree root so even nested block lambdas inside raw interpolation holes are never
    /// split internally.
    /// </summary>
    /// <param name="node">Starting syntax node.</param>
    /// <returns>
    /// <see langword="true"/> when any ancestor is an <see cref="InterpolatedStringExpressionSyntax"/>.
    /// </returns>
    private static bool _IsInsideInterpolatedString(SyntaxNode? node)
    {
        for (SyntaxNode? current = node; current is not null; current = current.Parent)
        {
            if (current is InterpolatedStringExpressionSyntax)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Builds a two-line candidate split at <paramref name="splitOffset"/> and verifies strict visible-length
    /// reduction.
    /// </summary>
    /// <param name="rawLine">Original line text.</param>
    /// <param name="splitOffset">Character offset inside <paramref name="rawLine"/>.</param>
    /// <param name="stateBefore">Mask state entering the line.</param>
    /// <param name="currentVisible">Visible length of the original line.</param>
    /// <param name="continuationIndent">Indentation for the continuation line.</param>
    /// <param name="newline">Line-ending sequence.</param>
    /// <param name="candidate">Receives the candidate two-line text on success.</param>
    /// <param name="firstLineVisible">Receives the visible length of the first line on success.</param>
    /// <returns>
    /// <see langword="true"/> when both halves are non-empty and maximum visible length strictly drops.
    /// </returns>
    private static bool _TryBuildSplit(
        string rawLine,
        int splitOffset,
        LineMaskState stateBefore,
        int currentVisible,
        string continuationIndent,
        string newline,
        out string candidate,
        out int firstLineVisible)
    {
        candidate = string.Empty;
        firstLineVisible = 0;

        if (splitOffset <= 0 || splitOffset >= rawLine.Length)
        {
            return false;
        }

        int leftEnd = splitOffset;
        while (leftEnd > 0 && (rawLine[leftEnd - 1] == ' ' || rawLine[leftEnd - 1] == '\t'))
        {
            leftEnd--;
        }

        int rightStart = splitOffset;
        while (rightStart < rawLine.Length && (rawLine[rightStart] == ' ' || rawLine[rightStart] == '\t'))
        {
            rightStart++;
        }

        if (leftEnd == 0 || rightStart >= rawLine.Length || !_HasNonWhitespaceBefore(rawLine, leftEnd))
        {
            return false;
        }

        string left = rawLine.Substring(0, leftEnd);
        string right = rawLine.Substring(rightStart);
        candidate = left + newline + continuationIndent + right;

        SourceText candidateText = SourceText.From(candidate);
        LineMaskState state = stateBefore;
        firstLineVisible = LineMasking.MeasureVisibleLength(candidateText, candidateText.Lines[0], ref state);
        int secondLineVisible = LineMasking.MeasureVisibleLength(candidateText, candidateText.Lines[1], ref state);
        int maxAfter = firstLineVisible > secondLineVisible
            ? firstLineVisible
            : secondLineVisible;
        return maxAfter < currentVisible;
    }

    /// <summary>
    /// Splices multiple break offsets right-to-left without shifting earlier offsets or removing non-space trivia.
    /// </summary>
    /// <param name="rawLine">Original line text.</param>
    /// <param name="breaks">Ordered list of ascending break offsets and their continuation indents.</param>
    /// <param name="newline">Line-ending sequence.</param>
    /// <returns>Multi-line replacement text.</returns>
    private static string _ApplyRightToLeftBreaks(
        string rawLine,
        List<(int Offset, string Indent)> breaks,
        string newline)
    {
        StringBuilder builder = new(rawLine.Length + (breaks.Count * 12));
        builder.Append(rawLine);

        for (int i = breaks.Count - 1; i >= 0; i--)
        {
            int offset = breaks[i].Offset;
            int leftEnd = offset;
            while (leftEnd > 0 && (builder[leftEnd - 1] == ' ' || builder[leftEnd - 1] == '\t'))
            {
                leftEnd--;
            }

            int rightStart = offset;
            while (rightStart < builder.Length && (builder[rightStart] == ' ' || builder[rightStart] == '\t'))
            {
                rightStart++;
            }

            builder.Remove(leftEnd, rightStart - leftEnd);
            builder.Insert(leftEnd, newline + breaks[i].Indent);
        }

        return builder.ToString();
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="rawLine"/> contains non-whitespace before
    /// <paramref name="end"/>.
    /// </summary>
    /// <param name="rawLine">Line text.</param>
    /// <param name="end">Exclusive end offset.</param>
    /// <returns><see langword="true"/> if any non-space character appears before <paramref name="end"/>.</returns>
    private static bool _HasNonWhitespaceBefore(string rawLine, int end) =>
        _HasNonWhitespaceBetween(rawLine, 0, end);

    /// <summary>
    /// Returns <see langword="true"/> when any non-whitespace character lies in
    /// [<paramref name="start"/>, <paramref name="end"/>).
    /// </summary>
    /// <param name="rawLine">Line text.</param>
    /// <param name="start">Inclusive start offset.</param>
    /// <param name="end">Exclusive end offset.</param>
    /// <returns><see langword="true"/> when the slice is not blank.</returns>
    private static bool _HasNonWhitespaceBetween(string rawLine, int start, int end)
    {
        for (int i = start; i < end; i++)
        {
            if (rawLine[i] != ' ' && rawLine[i] != '\t')
            {
                return true;
            }
        }

        return false;
    }

    #endregion
}
