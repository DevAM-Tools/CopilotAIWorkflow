// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace CSharpStyleChecker.CodeFixes;

/// <summary>
/// Applies multi-pass <c>CSC001</c> line wrapping across a document, project, or solution without dropping adjacent
/// edits. Stateless singleton; thread-safe across concurrent <see cref="FixAllContext"/> runs.
/// </summary>
/// <remarks>
/// Roslyn's built-in <see cref="WellKnownFixAllProviders.BatchFixer"/> merges single-pass spans and drops colliding
/// edits when two diagnostics touch nearby tokens or when one 280-character line needs multiple breaks.
/// </remarks>
/// <seealso cref="LineLengthCodeFixProvider"/>
/// <seealso cref="LineWrapper"/>
internal sealed class LineLengthFixAllProvider : FixAllProvider
{
    #region Singleton and scopes

    /// <summary>Title displayed for the multi-pass FixAll action.</summary>
    private const string _FixAllTitle = "Wrap lines exceeding maximum visible length";

    /// <summary>Scopes supported by this FixAll provider.</summary>
    private static readonly ImmutableArray<FixAllScope> _SupportedScopes = ImmutableArray.Create(
        FixAllScope.Document,
        FixAllScope.Project,
        FixAllScope.Solution);

    /// <summary>Prevents external construction of the stateless singleton.</summary>
    private LineLengthFixAllProvider()
    {
    }

    /// <summary>
    /// Shared stateless instance returned by <see cref="LineLengthCodeFixProvider.GetFixAllProvider"/>.
    /// </summary>
    public static LineLengthFixAllProvider Instance { get; } = new();

    /// <inheritdoc />
    public override IEnumerable<FixAllScope> GetSupportedFixAllScopes() => _SupportedScopes;

    #endregion

    #region FixAll execution

    /// <inheritdoc />
    public override async Task<CodeAction?> GetFixAsync(FixAllContext fixAllContext)
    {
        if (fixAllContext is null)
        {
            throw new ArgumentNullException(nameof(fixAllContext));
        }

        List<Document> targetDocuments = await _CollectTargetDocumentsAsync(fixAllContext).ConfigureAwait(false);
        if (targetDocuments.Count == 0)
        {
            return null;
        }

        return CodeAction.Create(
            _FixAllTitle,
            cancellationToken => _WrapDocumentsAsync(fixAllContext.Solution, targetDocuments, cancellationToken),
            equivalenceKey: LineLengthConfig.DiagnosticId);
    }

    /// <summary>
    /// Collects all documents in the requested <see cref="FixAllScope"/> that have <c>CSC001</c> diagnostics.
    /// </summary>
    /// <param name="context">Fix-all context from the host.</param>
    /// <returns>Documents containing at least one <c>CSC001</c> diagnostic.</returns>
    private static async Task<List<Document>> _CollectTargetDocumentsAsync(FixAllContext context)
    {
        List<Document> result = new();
        switch (context.Scope)
        {
            case FixAllScope.Document:
                if (context.Document is not null
                    && await _HasLineLengthDiagnosticsAsync(context, context.Document).ConfigureAwait(false))
                {
                    result.Add(context.Document);
                }

                break;

            case FixAllScope.Project:
                await _CollectProjectDocumentsAsync(context, context.Project, result).ConfigureAwait(false);
                break;

            case FixAllScope.Solution:
                foreach (Project project in context.Solution.Projects)
                {
                    await _CollectProjectDocumentsAsync(context, project, result).ConfigureAwait(false);
                }

                break;
        }

        return result;
    }

    /// <summary>Appends every C# document in <paramref name="project"/> that reports <c>CSC001</c>.</summary>
    /// <param name="context">Fix-all context supplying diagnostics.</param>
    /// <param name="project">Project to scan.</param>
    /// <param name="target">Receives matching documents.</param>
    private static async Task _CollectProjectDocumentsAsync(
        FixAllContext context,
        Project project,
        List<Document> target)
    {
        if (!string.Equals(project.Language, LanguageNames.CSharp, StringComparison.Ordinal))
        {
            return;
        }

        foreach (Document document in project.Documents)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            if (await _HasLineLengthDiagnosticsAsync(context, document).ConfigureAwait(false))
            {
                target.Add(document);
            }
        }
    }

    /// <summary>Checks whether <paramref name="document"/> currently carries any <c>CSC001</c> diagnostic.</summary>
    /// <param name="context">Fix-all context supplying diagnostics.</param>
    /// <param name="document">Document to inspect.</param>
    /// <returns><see langword="true"/> when at least one <c>CSC001</c> diagnostic is reported.</returns>
    private static async Task<bool> _HasLineLengthDiagnosticsAsync(FixAllContext context, Document document)
    {
        ImmutableArray<Diagnostic> diagnostics = await context.GetDocumentDiagnosticsAsync(document)
            .ConfigureAwait(false);
        for (int i = 0; i < diagnostics.Length; i++)
        {
            if (string.Equals(diagnostics[i].Id, LineLengthConfig.DiagnosticId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Applies validated multi-pass wrapping to every collected document in <paramref name="solution"/>.
    /// </summary>
    /// <param name="solution">Starting Roslyn solution.</param>
    /// <param name="documents">Documents containing <c>CSC001</c> diagnostics.</param>
    /// <param name="cancellationToken">Cancels document formatting.</param>
    /// <returns>Updated solution containing all validated document text changes.</returns>
    private static async Task<Solution> _WrapDocumentsAsync(
        Solution solution,
        List<Document> documents,
        CancellationToken cancellationToken)
    {
        Solution updatedSolution = solution;
        for (int i = 0; i < documents.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Document document = documents[i];
            SyntaxNode? root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            if (root is null)
            {
                continue;
            }

            SourceText text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
            AnalyzerConfigOptions options = document.Project.AnalyzerOptions.AnalyzerConfigOptionsProvider
                .GetOptions(root.SyntaxTree);
            int maxLength = LineLengthConfig.GetMaxLineLength(options);

            if (LineWrapper.TryWrapDocument(
                root.SyntaxTree,
                text,
                maxLength,
                cancellationToken,
                out SourceText wrappedText))
            {
                updatedSolution = updatedSolution.WithDocumentText(document.Id, wrappedText);
            }
        }

        return updatedSolution;
    }

    #endregion
}
