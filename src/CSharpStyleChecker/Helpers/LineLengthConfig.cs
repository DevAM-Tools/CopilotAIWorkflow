// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

#nullable enable

using System.Globalization;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

#if CSHARP_STYLE_CHECKER_CODEFIXES
namespace CSharpStyleChecker.CodeFixes.Helpers;
#else
namespace CSharpStyleChecker.Helpers;
#endif

/// <summary>
/// Shared configuration and line-measurement helpers for <c>CSC001</c> detection and formatting.
/// Stateless and thread-safe across concurrent analyzer and workspace actions.
/// </summary>
/// <remarks>
/// Compiled into both <c>CSharpStyleChecker</c> and <c>CSharpStyleChecker.CodeFixes</c> so neither assembly takes a
/// runtime load dependency on the other.
/// </remarks>
/// <seealso cref="LineMasking"/>
internal static class LineLengthConfig
{
    #region Constants and options

    /// <summary>Diagnostic identifier shared by the line-length analyzer and its code-fix provider.</summary>
    public const string DiagnosticId = "CSC001";

    /// <summary>EditorConfig key overriding the maximum visible line length.</summary>
    /// <remarks>
    /// Sync: README.md § CSharpStyleChecker; .github/skills/tech-csharp.md § Line length and formatting.
    /// </remarks>
    public const string MaxLineLengthKey = "build_property.csc_max_line_length";

    // FACT: repository-wide default visible width defined by copilot-instructions.md § 4.7 and tech-csharp.md.
    /// <summary>
    /// Default maximum visible characters per line when <see cref="MaxLineLengthKey"/> is unset or invalid.
    /// </summary>
    public const int DefaultMaxLineLength = 120;

    /// <summary>
    /// Reads the positive maximum visible line length from <paramref name="options"/>, or returns 120.
    /// </summary>
    /// <param name="options">
    /// Analyzer config options for the syntax tree, or <see langword="null"/> when absent.
    /// </param>
    /// <returns>A positive character limit; <see cref="DefaultMaxLineLength"/> when unset or non-positive.</returns>
    public static int GetMaxLineLength(AnalyzerConfigOptions? options)
    {
        if (options is not null
            && options.TryGetValue(MaxLineLengthKey, out string? value)
            && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
            && parsed > 0)
        {
            return parsed;
        }

        return DefaultMaxLineLength;
    }

    #endregion

    #region Line breaks and state measurement

    /// <summary>
    /// Detects the line-ending sequence used at <paramref name="preferredLineIndex"/> or elsewhere in
    /// <paramref name="text"/>.
    /// </summary>
    /// <param name="text">Source text being formatted; caller guarantees non-null.</param>
    /// <param name="preferredLineIndex">Zero-based line index inspected first.</param>
    /// <returns>
    /// <c>"\r\n"</c>, <c>"\n"</c>, or <c>"\r"</c>; defaults to <c>"\r\n"</c> when no line break exists in the file.
    /// </returns>
    public static string DetectNewLine(SourceText text, int preferredLineIndex)
    {
        if (preferredLineIndex >= 0 && preferredLineIndex < text.Lines.Count)
        {
            string? preferred = _TryReadLineBreak(text, text.Lines[preferredLineIndex]);
            if (preferred is not null)
            {
                return preferred;
            }
        }

        for (int i = 0; i < text.Lines.Count; i++)
        {
            string? detected = _TryReadLineBreak(text, text.Lines[i]);
            if (detected is not null)
            {
                return detected;
            }
        }

        return "\r\n";
    }

    /// <summary>
    /// Advances <see cref="LineMaskState"/> from the start of <paramref name="text"/> up to
    /// <paramref name="targetLineIndex"/>.
    /// </summary>
    /// <param name="text">Source text to scan; caller guarantees non-null.</param>
    /// <param name="targetLineIndex">Zero-based line index where measurement will continue.</param>
    /// <returns>Mask state entering <paramref name="targetLineIndex"/>.</returns>
    public static LineMaskState AdvanceStateBeforeLine(SourceText text, int targetLineIndex)
    {
        LineMaskState state = default;
        int limit = targetLineIndex < text.Lines.Count
            ? targetLineIndex
            : text.Lines.Count;
        for (int i = 0; i < limit; i++)
        {
            _ = LineMasking.MeasureVisibleLength(text, text.Lines[i], ref state);
        }

        return state;
    }

    /// <summary>
    /// Measures the maximum visible length across all lines of <paramref name="fragment"/> starting at
    /// <paramref name="initialState"/>.
    /// </summary>
    /// <param name="fragment">Candidate multi-line replacement text for one original line.</param>
    /// <param name="initialState">Mask state at the start of the replaced line.</param>
    /// <returns>Maximum visible character count among the lines in <paramref name="fragment"/>.</returns>
    public static int MeasureMaxVisibleLength(string fragment, LineMaskState initialState)
    {
        SourceText fragmentText = SourceText.From(fragment);
        LineMaskState state = initialState;
        int maxVisible = 0;
        for (int i = 0; i < fragmentText.Lines.Count; i++)
        {
            int visible = LineMasking.MeasureVisibleLength(fragmentText, fragmentText.Lines[i], ref state);
            if (visible > maxVisible)
            {
                maxVisible = visible;
            }
        }

        return maxVisible;
    }

    /// <summary>
    /// Reads the line-break string of a single <see cref="TextLine"/>, or returns <see langword="null"/> if absent.
    /// </summary>
    /// <param name="text">Backing source text.</param>
    /// <param name="line">Line whose trailing break is inspected.</param>
    /// <returns><c>"\r\n"</c>, <c>"\n"</c>, <c>"\r"</c>, or <see langword="null"/>.</returns>
    private static string? _TryReadLineBreak(SourceText text, TextLine line)
    {
        int breakLength = line.EndIncludingLineBreak - line.End;
        if (breakLength == 2)
        {
            return "\r\n";
        }

        if (breakLength == 1)
        {
            return text[line.End] == '\r'
                ? "\r"
                : "\n";
        }

        return null;
    }

    #endregion
}
