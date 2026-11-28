// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

using System.Collections.Immutable;
using CSharpStyleChecker.Diagnostics;
using CSharpStyleChecker.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace CSharpStyleChecker.Analyzers;

/// <summary>
/// Reports lines exceeding the configured maximum visible length.
/// Masks string and character literal contents. Counts comments and interpolation holes toward the limit.
/// </summary>
/// <seealso cref="LineLengthConfig"/>
/// <seealso cref="LineMasking"/>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class LineLengthAnalyzer : DiagnosticAnalyzer
{
    #region Analyzer registration

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(DiagnosticDescriptors.LineLength);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        AnalyzerGuard.RequireContext(context);
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxTreeAction(AnalyzeSyntaxTree);
    }

    #endregion

    #region Line-length analysis

    /// <summary>Scans every line in the syntax tree against the configured maximum visible length.</summary>
    /// <param name="context">Roslyn syntax-tree analysis context.</param>
    private static void AnalyzeSyntaxTree(SyntaxTreeAnalysisContext context)
    {
        AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(context.Tree);
        int maxLength = LineLengthConfig.GetMaxLineLength(options);

        SourceText text = context.Tree.GetText(context.CancellationToken);
        LineMaskState state = default;

        for (int lineIndex = 0; lineIndex < text.Lines.Count; lineIndex++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            TextLine textLine = text.Lines[lineIndex];

            // Always measure so open string / block-comment state advances on blank lines too.
            int visible = LineMasking.MeasureVisibleLength(text, textLine, ref state);
            if (visible > maxLength)
            {
                Location location = Location.Create(context.Tree, textLine.Span);
                Diagnostic diagnostic = Diagnostic.Create(
                    DiagnosticDescriptors.LineLength,
                    location,
                    maxLength,
                    visible);
                context.ReportDiagnostic(diagnostic);
            }
        }
    }

    #endregion
}
