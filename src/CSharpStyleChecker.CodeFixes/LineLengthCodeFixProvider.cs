// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace CSharpStyleChecker.CodeFixes;

/// <summary>
/// Wraps C# code lines and safe standalone prose comments reported by <c>CSC001</c> to the configured visible width.
/// Stateless MEF singleton; safe for concurrent IDE and <c>dotnet format analyzers</c> execution.
/// </summary>
/// <remarks>
/// Architecture: docs/architecture.md § CSharpStyleChecker.CodeFixes.
/// Unwrappable lines (masked literals, structured comments, broken syntax, unshrinkable tokens) register no action so
/// <c>CSC001</c> continues to report them during <c>dotnet build</c>.
/// </remarks>
/// <example>
/// Apply from the CLI:
/// <code>dotnet format analyzers App.csproj --no-restore --diagnostics CSC001</code>
/// </example>
/// <seealso cref="LineLengthFixAllProvider"/>
/// <seealso cref="LineWrapper"/>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(LineLengthCodeFixProvider))]
[Shared]
public sealed class LineLengthCodeFixProvider : CodeFixProvider
{
    #region Configuration and state

    /// <summary>Title displayed for the single-line code action in IDEs and formatters.</summary>
    private const string _ActionTitle = "Wrap line to maximum visible length";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(LineLengthConfig.DiagnosticId);

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider() => LineLengthFixAllProvider.Instance;

    #endregion

    #region Code-fix registration

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        // Guard default(CodeFixContext) and non-source TextDocument contexts: accessing context.Document throws
        // InvalidOperationException when the underlying document is null or not a C# source Document.
        if (context.Diagnostics.IsDefaultOrEmpty || context.TextDocument is not Document document)
        {
            return;
        }

        SyntaxNode? root = await document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        SourceText text = await document.GetTextAsync(context.CancellationToken).ConfigureAwait(false);
        AnalyzerConfigOptions options = document.Project.AnalyzerOptions.AnalyzerConfigOptionsProvider
            .GetOptions(root.SyntaxTree);
        int maxLength = LineLengthConfig.GetMaxLineLength(options);

        int lastRegisteredLine = -1;
        foreach (Diagnostic diagnostic in context.Diagnostics)
        {
            if (!string.Equals(diagnostic.Id, LineLengthConfig.DiagnosticId, StringComparison.Ordinal))
            {
                continue;
            }

            Location location = diagnostic.Location;
            if (!location.IsInSource || location.SourceTree != root.SyntaxTree)
            {
                continue;
            }

            int start = location.SourceSpan.Start;
            if (start < 0 || start > text.Length)
            {
                continue;
            }

            int lineIndex = text.Lines.GetLineFromPosition(start).LineNumber;
            if (lineIndex == lastRegisteredLine)
            {
                continue;
            }

            if (LineWrapper.TryWrapSingleLineMultiPass(
                root.SyntaxTree,
                text,
                lineIndex,
                maxLength,
                context.CancellationToken,
                out SourceText wrappedText))
            {
                lastRegisteredLine = lineIndex;
                Document updatedDocument = document.WithText(wrappedText);
                CodeAction action = CodeAction.Create(
                    _ActionTitle,
                    _ => Task.FromResult(updatedDocument),
                    equivalenceKey: LineLengthConfig.DiagnosticId);
                context.RegisterCodeFix(action, diagnostic);
            }
        }
    }

    #endregion
}
