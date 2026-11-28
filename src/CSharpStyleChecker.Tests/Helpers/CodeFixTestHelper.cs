// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using CSharpStyleChecker.Analyzers;
using CSharpStyleChecker.CodeFixes;
using InvariantStringHelper;
using Document = Microsoft.CodeAnalysis.Document;

namespace CSharpStyleChecker.Tests.Helpers;

/// <summary>
/// In-memory Roslyn workspace harness for testing <see cref="LineLengthCodeFixProvider"/>,
/// <see cref="LineLengthFixAllProvider"/>, all nine <c>CSharpStyleChecker</c> analyzers, and emitted method CIL bytes.
/// </summary>
internal static class CodeFixTestHelper
{
    private static readonly string[] _Csc001DiagnosticIds = ["CSC001"];

    private static readonly ImmutableArray<MetadataReference> _MetadataReferences = _BuildMetadataReferences();

    private static readonly ImmutableArray<DiagnosticAnalyzer> _AllAnalyzers = ImmutableArray.Create<DiagnosticAnalyzer>(
        new LineLengthAnalyzer(),
        new NoVarAnalyzer(),
        new PrivateNamingAnalyzer(),
        new TaskBlockingAnalyzer(),
        new GlobalUsingsAnalyzer(),
        new MultipleExitsPerLineAnalyzer(),
        new VolatileFieldAccessAnalyzer(),
        new TargetTypedCreationAnalyzer(),
        new InvariantCultureFormattingAnalyzer());

    /// <summary>Runs <see cref="LineLengthAnalyzer"/> and registers single-diagnostic code fixes on <paramref name="source"/>.</summary>
    public static async Task<(string Formatted, int RegisteredActions)> FormatSingleFixAsync(
        string source,
        string? maxLineLength = null,
        LineLengthCodeFixProvider? provider = null)
    {
        using AdhocWorkspace workspace = new();
        (Project project, Document document) = _CreateSingleDocumentProject(workspace, source, maxLineLength);
        ImmutableArray<Diagnostic> diagnostics = await _GetLineLengthDiagnosticsAsync(project, document);
        LineLengthCodeFixProvider activeProvider = provider ?? new LineLengthCodeFixProvider();

        List<CodeAction> actions = new();
        foreach (Diagnostic diagnostic in diagnostics)
        {
            CodeFixContext context = new(
                document,
                diagnostic,
                (action, _) => actions.Add(action),
                CancellationToken.None);
            await activeProvider.RegisterCodeFixesAsync(context);
        }

        if (actions.Count == 0)
        {
            return (source, 0);
        }

        ImmutableArray<CodeActionOperation> operations = await actions[0].GetOperationsAsync(CancellationToken.None);
        foreach (CodeActionOperation operation in operations)
        {
            if (operation is ApplyChangesOperation applyChanges)
            {
                Document? updated = applyChanges.ChangedSolution.GetDocument(document.Id);
                if (updated is not null)
                {
                    SourceText updatedText = await updated.GetTextAsync(CancellationToken.None);
                    return (updatedText.ToString(), actions.Count);
                }
            }
        }

        return (source, actions.Count);
    }

    /// <summary>Runs <see cref="LineLengthCodeFixProvider.GetFixAllProvider"/> on one document.</summary>
    public static async Task<(string Formatted, bool Changed)> FormatFixAllAsync(
        string source,
        string? maxLineLength = null,
        FixAllScope scope = FixAllScope.Document,
        LineLengthCodeFixProvider? provider = null)
    {
        using AdhocWorkspace workspace = new();
        (Project project, Document document) = _CreateSingleDocumentProject(workspace, source, maxLineLength);
        LineLengthCodeFixProvider activeProvider = provider ?? new LineLengthCodeFixProvider();
        FixAllProvider fixAllProvider = activeProvider.GetFixAllProvider();

        FixAllContext fixAllContext = new(
            document,
            activeProvider,
            scope,
            "CSC001",
            _Csc001DiagnosticIds,
            new _LineLengthDiagnosticProvider(),
            CancellationToken.None);

        CodeAction? action = await fixAllProvider.GetFixAsync(fixAllContext);
        if (action is null)
        {
            return (source, false);
        }

        ImmutableArray<CodeActionOperation> operations = await action.GetOperationsAsync(CancellationToken.None);
        foreach (CodeActionOperation operation in operations)
        {
            if (operation is ApplyChangesOperation applyChanges)
            {
                Document? updated = applyChanges.ChangedSolution.GetDocument(document.Id);
                if (updated is not null)
                {
                    SourceText updatedText = await updated.GetTextAsync(CancellationToken.None);
                    string formatted = updatedText.ToString();
                    return (formatted, !string.Equals(formatted, source, StringComparison.Ordinal));
                }
            }
        }

        return (source, false);
    }

    /// <summary>Runs <see cref="LineLengthFixAllProvider"/> across multiple projects/documents for Project or Solution scope.</summary>
    public static async Task<IReadOnlyDictionary<string, string>> FormatMultiProjectFixAllAsync(
        IReadOnlyList<(string ProjectName, string FileName, string Source)> files,
        FixAllScope scope,
        string? maxLineLength = null)
    {
        using AdhocWorkspace workspace = new();
        Solution solution = workspace.CurrentSolution;
        Dictionary<string, ProjectId> projectsByName = new(StringComparer.Ordinal);
        List<(string Key, DocumentId Id)> documentIds = new();
        DocumentId? anchorDocId = null;

        foreach ((string projectName, string fileName, string source) in files)
        {
            if (!projectsByName.TryGetValue(projectName, out ProjectId? projectId))
            {
                projectId = ProjectId.CreateNewId(projectName);
                ProjectInfo info = ProjectInfo.Create(
                    projectId,
                    VersionStamp.Create(),
                    projectName,
                    projectName,
                    LanguageNames.CSharp,
                    compilationOptions: _CreateCompilationOptions(),
                    parseOptions: _CreateParseOptions(),
                    metadataReferences: _MetadataReferences);
                solution = solution.AddProject(info);
                if (maxLineLength is not null)
                {
                    solution = solution.WithProjectAnalyzerConfigOptions(projectId, maxLineLength);
                }

                projectsByName[projectName] = projectId;
            }

            DocumentId docId = DocumentId.CreateNewId(projectId, fileName);
            solution = solution.AddDocument(
                DocumentInfo.Create(
                    docId,
                    fileName,
                    loader: TextLoader.From(TextAndVersion.Create(SourceText.From(source), VersionStamp.Create())),
                    filePath: "/" + fileName));
            documentIds.Add((projectName + "/" + fileName, docId));
            anchorDocId ??= docId;
        }

        workspace.TryApplyChanges(solution);
        Document anchorDocument = workspace.CurrentSolution.GetDocument(anchorDocId!)!;
        LineLengthCodeFixProvider provider = new();
        FixAllContext context = new(
            anchorDocument,
            provider,
            scope,
            "CSC001",
            _Csc001DiagnosticIds,
            new _LineLengthDiagnosticProvider(),
            CancellationToken.None);

        CodeAction? action = await provider.GetFixAllProvider().GetFixAsync(context);
        Solution finalSolution = workspace.CurrentSolution;
        if (action is not null)
        {
            ImmutableArray<CodeActionOperation> operations = await action.GetOperationsAsync(CancellationToken.None);
            foreach (CodeActionOperation operation in operations)
            {
                if (operation is ApplyChangesOperation applyChanges)
                {
                    finalSolution = applyChanges.ChangedSolution;
                }
            }
        }

        Dictionary<string, string> results = new(StringComparer.Ordinal);
        foreach ((string key, DocumentId docId) in documentIds)
        {
            SourceText text = await finalSolution.GetDocument(docId)!.GetTextAsync(CancellationToken.None);
            results[key] = text.ToString();
        }

        return results;
    }

    /// <summary>Compiles <paramref name="source"/> with all nine <c>CSharpStyleChecker</c> analyzers and XML doc diagnostics.</summary>
    public static async Task<ImmutableArray<Diagnostic>> GetAllDiagnosticsAsync(
        string source,
        string? globalUsingsSource = null,
        string? maxLineLength = null)
    {
        using AdhocWorkspace workspace = new();
        (Project project, _) = _CreateSingleDocumentProject(
            workspace,
            source,
            maxLineLength,
            globalUsingsSource);
        Compilation compilation = (await project.GetCompilationAsync(CancellationToken.None))!;
        CompilationWithAnalyzers withAnalyzers = compilation.WithAnalyzers(_AllAnalyzers, project.AnalyzerOptions);
        ImmutableArray<Diagnostic> all = await withAnalyzers.GetAllDiagnosticsAsync(CancellationToken.None);

        ImmutableArray<Diagnostic>.Builder relevant = ImmutableArray.CreateBuilder<Diagnostic>();
        foreach (Diagnostic diagnostic in all)
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error
                || diagnostic.Severity == DiagnosticSeverity.Warning)
            {
                relevant.Add(diagnostic);
            }
        }

        return relevant.ToImmutable();
    }

    /// <summary>Compiles <paramref name="source"/> in Release and returns each method's raw emitted CIL byte array.</summary>
    public static IReadOnlyDictionary<string, byte[]> EmitMethodIlMap(string source, string? globalUsingsSource = null)
    {
        List<SyntaxTree> trees = new()
        {
            CSharpSyntaxTree.ParseText(source, _CreateParseOptions(), "Test.cs"),
        };
        if (globalUsingsSource is not null)
        {
            trees.Add(CSharpSyntaxTree.ParseText(globalUsingsSource, _CreateParseOptions(), "GlobalUsings.cs"));
        }

        CSharpCompilation compilation = CSharpCompilation.Create(
            "IlEquivalenceCheck",
            trees,
            _MetadataReferences,
            _CreateCompilationOptions());

        using MemoryStream peStream = new();
        Microsoft.CodeAnalysis.Emit.EmitResult emitResult = compilation.Emit(peStream);
        if (!emitResult.Success)
        {
            throw new InvalidOperationException("Compilation failed: " + string.Join("; ", emitResult.Diagnostics));
        }

        peStream.Position = 0;
        using PEReader peReader = new(peStream);
        MetadataReader metadata = peReader.GetMetadataReader();
        Dictionary<string, byte[]> ilByMethod = new(StringComparer.Ordinal);

        foreach (MethodDefinitionHandle handle in metadata.MethodDefinitions)
        {
            MethodDefinition method = metadata.GetMethodDefinition(handle);
            if (method.RelativeVirtualAddress == 0)
            {
                continue;
            }

            TypeDefinition declaringType = metadata.GetTypeDefinition(method.GetDeclaringType());
            string key = metadata.GetString(declaringType.Name) + "." + metadata.GetString(method.Name);
            byte[] ilBytes = peReader.GetMethodBody(method.RelativeVirtualAddress).GetILBytes() ?? Array.Empty<byte>();
            ilByMethod[key] = ilBytes;
        }

        return ilByMethod;
    }

    private static (Project Project, Document Document) _CreateSingleDocumentProject(
        AdhocWorkspace workspace,
        string source,
        string? maxLineLength,
        string? globalUsingsSource = null)
    {
        ProjectId projectId = ProjectId.CreateNewId("TestProject");
        ProjectInfo projectInfo = ProjectInfo.Create(
            projectId,
            VersionStamp.Create(),
            "TestProject",
            "TestProject",
            LanguageNames.CSharp,
            compilationOptions: _CreateCompilationOptions(),
            parseOptions: _CreateParseOptions(),
            metadataReferences: _MetadataReferences);

        Solution solution = workspace.CurrentSolution.AddProject(projectInfo);
        if (maxLineLength is not null)
        {
            solution = solution.WithProjectAnalyzerConfigOptions(projectId, maxLineLength);
        }

        if (globalUsingsSource is not null)
        {
            DocumentId globalUsingsId = DocumentId.CreateNewId(projectId, "GlobalUsings.cs");
            solution = solution.AddDocument(
                DocumentInfo.Create(
                    globalUsingsId,
                    "GlobalUsings.cs",
                    loader: TextLoader.From(
                        TextAndVersion.Create(SourceText.From(globalUsingsSource), VersionStamp.Create())),
                    filePath: "/GlobalUsings.cs"));
        }

        DocumentId documentId = DocumentId.CreateNewId(projectId, "Test.cs");
        solution = solution.AddDocument(
            DocumentInfo.Create(
                documentId,
                "Test.cs",
                loader: TextLoader.From(TextAndVersion.Create(SourceText.From(source), VersionStamp.Create())),
                filePath: "/Test.cs"));
        workspace.TryApplyChanges(solution);

        Project project = workspace.CurrentSolution.GetProject(projectId)!;
        Document document = project.GetDocument(documentId)!;
        return (project, document);
    }

    private static async Task<ImmutableArray<Diagnostic>> _GetLineLengthDiagnosticsAsync(
        Project project,
        Document document)
    {
        Compilation compilation = (await project.GetCompilationAsync(CancellationToken.None))!;
        CompilationWithAnalyzers withAnalyzers = compilation.WithAnalyzers(
            ImmutableArray.Create<DiagnosticAnalyzer>(new LineLengthAnalyzer()),
            project.AnalyzerOptions);
        SyntaxTree tree = (await document.GetSyntaxTreeAsync(CancellationToken.None))!;
        ImmutableArray<Diagnostic> all = await withAnalyzers.GetAnalyzerDiagnosticsAsync(CancellationToken.None);
        ImmutableArray<Diagnostic>.Builder filtered = ImmutableArray.CreateBuilder<Diagnostic>();
        foreach (Diagnostic diagnostic in all)
        {
            if (diagnostic.Location.SourceTree == tree)
            {
                filtered.Add(diagnostic);
            }
        }

        return filtered.ToImmutable();
    }

    private static CSharpCompilationOptions _CreateCompilationOptions() =>
        new(
            OutputKind.DynamicallyLinkedLibrary,
            optimizationLevel: OptimizationLevel.Release,
            nullableContextOptions: NullableContextOptions.Enable,
            deterministic: true);

    private static CSharpParseOptions _CreateParseOptions() =>
        new(LanguageVersion.Preview, DocumentationMode.Diagnose);

    private static ImmutableArray<MetadataReference> _BuildMetadataReferences()
    {
        HashSet<string> paths = new(StringComparer.OrdinalIgnoreCase);
        void AddAssembly(Assembly assembly)
        {
            if (!string.IsNullOrEmpty(assembly.Location))
            {
                paths.Add(assembly.Location);
            }
        }

        AddAssembly(typeof(object).Assembly);
        AddAssembly(typeof(Console).Assembly);
        AddAssembly(typeof(System.Linq.Enumerable).Assembly);
        AddAssembly(typeof(Dictionary<string, int>).Assembly);
        AddAssembly(typeof(InvariantText).Assembly);
        AddAssembly(System.Reflection.Assembly.Load("System.Runtime"));

        ImmutableArray<MetadataReference>.Builder builder = ImmutableArray.CreateBuilder<MetadataReference>();
        foreach (string path in paths)
        {
            builder.Add(MetadataReference.CreateFromFile(path));
        }

        return builder.ToImmutable();
    }

    private static Solution WithProjectAnalyzerConfigOptions(
        this Solution solution,
        ProjectId projectId,
        string maxLineLength)
    {
        string editorConfig = "root = true\n\n[*.cs]\nbuild_property.csc_max_line_length = " + maxLineLength + "\n";
        DocumentId configId = DocumentId.CreateNewId(projectId, ".editorconfig");
        return solution.AddAnalyzerConfigDocument(
            configId,
            ".editorconfig",
            SourceText.From(editorConfig),
            filePath: "/.editorconfig");
    }

    private sealed class _LineLengthDiagnosticProvider : FixAllContext.DiagnosticProvider
    {
        public override async Task<IEnumerable<Diagnostic>> GetDocumentDiagnosticsAsync(
            Document document,
            CancellationToken cancellationToken)
        {
            return await _GetLineLengthDiagnosticsAsync(document.Project, document);
        }

        public override Task<IEnumerable<Diagnostic>> GetAllDiagnosticsAsync(
            Project project,
            CancellationToken cancellationToken) =>
            GetProjectDiagnosticsAsync(project, cancellationToken);

        public override async Task<IEnumerable<Diagnostic>> GetProjectDiagnosticsAsync(
            Project project,
            CancellationToken cancellationToken)
        {
            Compilation compilation = (await project.GetCompilationAsync(cancellationToken))!;
            CompilationWithAnalyzers withAnalyzers = compilation.WithAnalyzers(
                ImmutableArray.Create<DiagnosticAnalyzer>(new LineLengthAnalyzer()),
                project.AnalyzerOptions);
            return await withAnalyzers.GetAnalyzerDiagnosticsAsync(cancellationToken);
        }
    }
}
