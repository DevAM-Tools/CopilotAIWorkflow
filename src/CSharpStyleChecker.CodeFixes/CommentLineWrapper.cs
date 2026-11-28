// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace CSharpStyleChecker.CodeFixes;

/// <summary>
/// Wraps standalone <c>///</c> and <c>//</c> prose lines at word boundaries while protecting XML comments, inline
/// <c>&lt;c&gt;</c> code spans, XML tags, and Markdown links. Stateless and thread-safe.
/// </summary>
/// <remarks>
/// Trailing <c>//</c> comments on short or unbreakable code lines are intentionally left untouched so a continuation
/// comment is never detached between a control header and <c>{</c> or onto the leading trivia of the next statement.
/// </remarks>
/// <seealso cref="LineWrapper"/>
/// <seealso cref="PostWrapValidator"/>
internal static class CommentLineWrapper
{
    #region Standalone prose comment wrapping

    /// <summary>
    /// Wraps a standalone <c>///</c> or <c>//</c> prose comment line at the rightmost safe whitespace within
    /// <paramref name="maxLength"/>.
    /// </summary>
    /// <param name="rawLine">Raw line text without trailing line break.</param>
    /// <param name="lineSpan">Span of the line in source text.</param>
    /// <param name="leadingIndent">Leading horizontal whitespace of the line.</param>
    /// <param name="stateBefore">Line-masking state entering the line.</param>
    /// <param name="currentVisible">Measured visible length of the original line.</param>
    /// <param name="maxLength">Configured maximum visible line length.</param>
    /// <param name="newline">File line-ending sequence.</param>
    /// <param name="change">Receives the text change when <see langword="true"/>.</param>
    /// <param name="addedLines">Receives inserted line count when <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when a safe word wrap strictly reduced visible line length.</returns>
    public static bool TryWrapStandaloneComment(
        string rawLine,
        TextSpan lineSpan,
        string leadingIndent,
        LineMaskState stateBefore,
        int currentVisible,
        int maxLength,
        string newline,
        out TextChange change,
        out int addedLines)
    {
        change = default;
        addedLines = 0;

        if (!_TryParseStandalonePrefix(rawLine, leadingIndent.Length, out string marker, out string body)
            || !_IsSafeProseBody(body, out List<(int Start, int End)> protectedSpans))
        {
            return false;
        }

        string continuationPrefix = leadingIndent + marker + " ";
        int prefixLength = continuationPrefix.Length;
        if (!_TrySplitBodyAtSafeSpace(
            body,
            protectedSpans,
            prefixLength,
            maxLength,
            out string firstPart,
            out string restPart))
        {
            return false;
        }

        string replacement = continuationPrefix + firstPart + newline + continuationPrefix + restPart;
        if (LineLengthConfig.MeasureMaxVisibleLength(replacement, stateBefore) >= currentVisible)
        {
            return false;
        }

        change = new TextChange(lineSpan, replacement);
        addedLines = 1;
        return true;
    }

    #endregion

    #region Prose safety and protected-span scanner

    /// <summary>
    /// Parses a standalone <c>///</c> or <c>//</c> prefix, rejecting <c>////</c> banner lines.
    /// </summary>
    /// <param name="rawLine">Raw line text.</param>
    /// <param name="trimmedStart">Index of the first non-whitespace character.</param>
    /// <param name="marker">Receives <c>"///"</c> or <c>"//"</c>.</param>
    /// <param name="body">Receives the trimmed comment payload after the marker.</param>
    /// <returns>
    /// <see langword="true"/> when the line is a standalone <c>//</c> or <c>///</c> comment with text.
    /// </returns>
    private static bool _TryParseStandalonePrefix(
        string rawLine,
        int trimmedStart,
        out string marker,
        out string body)
    {
        marker = string.Empty;
        body = string.Empty;

        if (trimmedStart + 1 >= rawLine.Length
            || rawLine[trimmedStart] != '/'
            || rawLine[trimmedStart + 1] != '/')
        {
            return false;
        }

        int afterMarker;
        if (trimmedStart + 2 < rawLine.Length && rawLine[trimmedStart + 2] == '/')
        {
            // Reject four or more leading slashes (decorative banner lines).
            if (trimmedStart + 3 < rawLine.Length && rawLine[trimmedStart + 3] == '/')
            {
                return false;
            }

            marker = "///";
            afterMarker = trimmedStart + 3;
        }
        else
        {
            marker = "//";
            afterMarker = trimmedStart + 2;
        }

        body = rawLine.Substring(afterMarker).Trim();
        return body.Length > 0;
    }

    /// <summary>
    /// Rejects structured comment lines (code blocks, tables, list items, <c>Sync:</c> couplers, unbalanced markup)
    /// and collects atomic non-splittable intervals for safe prose lines.
    /// </summary>
    /// <param name="body">Trimmed comment payload.</param>
    /// <param name="protectedSpans">Receives sorted protected intervals [<c>Start</c>, <c>End</c>).</param>
    /// <returns><see langword="true"/> when <paramref name="body"/> is safe to word-wrap.</returns>
    private static bool _IsSafeProseBody(string body, out List<(int Start, int End)> protectedSpans)
    {
        protectedSpans = new();

        if (_ContainsStructuredToken(body) || _StartsWithListMarker(body))
        {
            return false;
        }

        // Invariant: scan <!-- ... --> and <c>...</c> before <...> so '>' inside <c>x => y</c> never closes a tag;
        // _TrySplitBodyAtSafeSpace relies on non-overlapping sorted spans.
        int i = 0;
        while (i < body.Length)
        {
            if (_StartsWithOrdinal(body, i, "<!--"))
            {
                int close = body.IndexOf("-->", i + 4, StringComparison.Ordinal);
                if (close < 0)
                {
                    return false;
                }

                protectedSpans.Add((i, close + 3));
                i = close + 3;
                continue;
            }

            if (_StartsWithOrdinal(body, i, "<c>"))
            {
                int close = body.IndexOf("</c>", i + 3, StringComparison.Ordinal);
                if (close < 0)
                {
                    return false;
                }

                protectedSpans.Add((i, close + 4));
                i = close + 4;
                continue;
            }

            if (body[i] == '<')
            {
                int close = body.IndexOf('>', i + 1);
                if (close < 0)
                {
                    return false;
                }

                protectedSpans.Add((i, close + 1));
                i = close + 1;
                continue;
            }

            if (body[i] == '[')
            {
                if (_TryReadMarkdownLinkEnd(body, i, out int linkEnd))
                {
                    protectedSpans.Add((i, linkEnd));
                    i = linkEnd;
                    continue;
                }
            }

            if (body[i] == '|')
            {
                // Unprotected pipe indicates a Markdown or ASCII table row.
                return false;
            }

            i++;
        }

        return true;
    }

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="body"/> contains a block-markup or <c>Sync:</c> marker.
    /// </summary>
    /// <param name="body">Comment payload.</param>
    /// <returns><see langword="true"/> when the line must be left untouched.</returns>
    private static bool _ContainsStructuredToken(string body) =>
        body.IndexOf("<code>", StringComparison.OrdinalIgnoreCase) >= 0
        || body.IndexOf("</code>", StringComparison.OrdinalIgnoreCase) >= 0
        || body.IndexOf("<pre>", StringComparison.OrdinalIgnoreCase) >= 0
        || body.IndexOf("</pre>", StringComparison.OrdinalIgnoreCase) >= 0
        || body.IndexOf("<example>", StringComparison.OrdinalIgnoreCase) >= 0
        || body.IndexOf("</example>", StringComparison.OrdinalIgnoreCase) >= 0
        || body.IndexOf("<list", StringComparison.OrdinalIgnoreCase) >= 0
        || body.IndexOf("</list>", StringComparison.OrdinalIgnoreCase) >= 0
        || body.IndexOf("<item>", StringComparison.OrdinalIgnoreCase) >= 0
        || body.IndexOf("</item>", StringComparison.OrdinalIgnoreCase) >= 0
        || body.IndexOf("```", StringComparison.Ordinal) >= 0
        || body.IndexOf("Sync:", StringComparison.Ordinal) >= 0;

    /// <summary>
    /// Returns <see langword="true"/> when <paramref name="body"/> begins with a bullet or numbered list item.
    /// </summary>
    /// <param name="body">Trimmed comment payload.</param>
    /// <returns><see langword="true"/> for <c>- </c>, <c>* </c>, <c>+ </c>, or <c>1. </c> list prefixes.</returns>
    private static bool _StartsWithListMarker(string body)
    {
        if (body.Length >= 2
            && (body[0] == '-' || body[0] == '*' || body[0] == '+')
            && body[1] == ' ')
        {
            return true;
        }

        int digits = 0;
        while (digits < body.Length && body[digits] >= '0' && body[digits] <= '9')
        {
            digits++;
        }

        return digits > 0
            && digits + 1 < body.Length
            && body[digits] == '.'
            && body[digits + 1] == ' ';
    }

    /// <summary>
    /// Attempts to parse a Markdown link <c>[label](target)</c> starting at <paramref name="start"/>.
    /// </summary>
    /// <param name="body">Comment payload.</param>
    /// <param name="start">Index of opening <c>'['</c>.</param>
    /// <param name="end">Receives exclusive end index right after <c>')'</c> on success.</param>
    /// <returns><see langword="true"/> when a complete Markdown link starts at <paramref name="start"/>.</returns>
    private static bool _TryReadMarkdownLinkEnd(string body, int start, out int end)
    {
        end = 0;
        int closeBracket = body.IndexOf("](", start + 1, StringComparison.Ordinal);
        if (closeBracket < 0)
        {
            return false;
        }

        int closeParen = body.IndexOf(')', closeBracket + 2);
        if (closeParen < 0)
        {
            return false;
        }

        end = closeParen + 1;
        return true;
    }

    /// <summary>
    /// Picks the best unprotected whitespace in <paramref name="body"/> to split into two non-empty halves.
    /// </summary>
    /// <param name="body">Trimmed comment payload.</param>
    /// <param name="firstLinePrefixLength">Length of indentation plus comment marker and space.</param>
    /// <param name="maxLength">Configured maximum visible length.</param>
    /// <param name="protectedSpans">Non-splittable markup intervals.</param>
    /// <param name="firstPart">Receives the first-line trimmed segment on success.</param>
    /// <param name="restPart">Receives the continuation-line trimmed segment on success.</param>
    /// <returns><see langword="true"/> when a safe split point exists.</returns>
    private static bool _TrySplitBodyAtSafeSpace(
        string body,
        List<(int Start, int End)> protectedSpans,
        int firstLinePrefixLength,
        int maxLength,
        out string firstPart,
        out string restPart)
    {
        firstPart = string.Empty;
        restPart = string.Empty;

        int bestFitIndex = -1;
        int firstFallbackIndex = -1;

        for (int i = 1; i < body.Length - 1; i++)
        {
            if (body[i] != ' ' && body[i] != '\t')
            {
                continue;
            }

            if (_IsInsideProtectedSpan(i, protectedSpans))
            {
                continue;
            }

            int trimmedLeftEnd = i;
            while (trimmedLeftEnd > 0 && (body[trimmedLeftEnd - 1] == ' ' || body[trimmedLeftEnd - 1] == '\t'))
            {
                trimmedLeftEnd--;
            }

            if (trimmedLeftEnd == 0)
            {
                continue;
            }

            int rightStart = i + 1;
            while (rightStart < body.Length && (body[rightStart] == ' ' || body[rightStart] == '\t'))
            {
                rightStart++;
            }

            if (rightStart >= body.Length)
            {
                continue;
            }

            int candidateFirstLength = firstLinePrefixLength + trimmedLeftEnd;
            if (candidateFirstLength <= maxLength)
            {
                bestFitIndex = i;
            }
            else if (firstFallbackIndex < 0)
            {
                firstFallbackIndex = i;
            }
        }

        int splitIndex = bestFitIndex >= 0
            ? bestFitIndex
            : firstFallbackIndex;
        if (splitIndex < 0)
        {
            return false;
        }

        firstPart = body.Substring(0, splitIndex).TrimEnd();
        restPart = body.Substring(splitIndex + 1).TrimStart();
        return firstPart.Length > 0 && restPart.Length > 0;
    }

    /// <summary>Checks whether <paramref name="index"/> lies inside any interval of <paramref name="spans"/>.</summary>
    /// <param name="index">Character index in the comment body.</param>
    /// <param name="spans">Sorted protected intervals.</param>
    /// <returns><see langword="true"/> when splitting at <paramref name="index"/> is forbidden.</returns>
    private static bool _IsInsideProtectedSpan(int index, List<(int Start, int End)> spans)
    {
        for (int i = 0; i < spans.Count; i++)
        {
            if (index >= spans[i].Start && index < spans[i].End)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Checks whether <paramref name="text"/> matches <paramref name="value"/> at <paramref name="index"/>.
    /// </summary>
    /// <param name="text">Source string.</param>
    /// <param name="index">Starting index.</param>
    /// <param name="value">Literal prefix to compare.</param>
    /// <returns><see langword="true"/> on exact ordinal match.</returns>
    private static bool _StartsWithOrdinal(string text, int index, string value) =>
        index + value.Length <= text.Length
        && string.CompareOrdinal(text, index, value, 0, value.Length) == 0;

    #endregion
}
