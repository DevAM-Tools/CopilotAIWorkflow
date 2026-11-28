// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Composition.Hosting;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using CSharpStyleChecker.Analyzers;
using CSharpStyleChecker.CodeFixes;
using CSharpStyleChecker.Tests.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;

namespace CSharpStyleChecker.Tests.CodeFixes;

/// <summary>Verifies assembly isolation, MEF export metadata, and 9-analyzer integration for <see cref="LineLengthCodeFixProvider"/>.</summary>
public sealed class WorkspaceIsolationTests
{
    private const string _GlobalUsings = """
        global using System;
        global using System.Globalization;
        global using static InvariantStringHelper.InvariantText;
        """;

    [Test, Property("Card", "TEST-STYLE-WORKSPACE-ISOLATION")]
    public async Task AssembliesMaintainWorkspaceIsolationMefExportAndNineAnalyzerEndToEndCleanliness()
    {
        Assembly analyzerAssembly = typeof(LineLengthAnalyzer).Assembly;
        Assembly codeFixesAssembly = typeof(LineLengthCodeFixProvider).Assembly;

        AssemblyName[] analyzerRefs = analyzerAssembly.GetReferencedAssemblies();
        await Assert.That(analyzerRefs.Any(r =>
            (r.Name ?? string.Empty).Contains("Workspaces", StringComparison.OrdinalIgnoreCase)
            || (r.Name ?? string.Empty).Contains("CodeFixes", StringComparison.OrdinalIgnoreCase)))
            .IsFalse();

        AssemblyName[] codeFixRefs = codeFixesAssembly.GetReferencedAssemblies();
        await Assert.That(codeFixRefs.Any(r =>
            string.Equals(r.Name, "CSharpStyleChecker", StringComparison.OrdinalIgnoreCase)))
            .IsFalse();

        Type[] analyzerTypesInCodeFixes = codeFixesAssembly.GetTypes()
            .Where(t => typeof(DiagnosticAnalyzer).IsAssignableFrom(t) && !t.IsAbstract)
            .ToArray();
        await Assert.That(analyzerTypesInCodeFixes.Length).IsEqualTo(0);

        ExportCodeFixProviderAttribute? exportAttr = typeof(LineLengthCodeFixProvider)
            .GetCustomAttribute<ExportCodeFixProviderAttribute>();
        SharedAttribute? sharedAttr = typeof(LineLengthCodeFixProvider)
            .GetCustomAttribute<SharedAttribute>();

        await Assert.That(exportAttr).IsNotNull();
        await Assert.That(exportAttr!.Languages).Contains(LanguageNames.CSharp);
        await Assert.That(exportAttr.Name).IsEqualTo(nameof(LineLengthCodeFixProvider));
        await Assert.That(sharedAttr).IsNotNull();

        using CompositionHost host = new ContainerConfiguration()
            .WithAssembly(codeFixesAssembly)
            .CreateContainer();
        List<CodeFixProvider> exported = host.GetExports<CodeFixProvider>().ToList();
        await Assert.That(exported.Count).IsEqualTo(1);
        await Assert.That(exported[0]).IsTypeOf<LineLengthCodeFixProvider>();
        await Assert.That(exported[0].FixableDiagnosticIds.Length).IsEqualTo(1);
        await Assert.That(exported[0].FixableDiagnosticIds[0]).IsEqualTo("CSC001");

        const string source = """
            namespace Sample;

            /// <summary>End-to-end sample verifying all nine style rules after automatic CSC001 line wrapping.</summary>
            public sealed class EndToEndFixture
            {
                /// <summary>Formats a summary string using invariant interpolation and returns it cleanly.</summary>
                /// <param name="first">First count.</param>
                /// <param name="second">Second count.</param>
                /// <param name="third">Third count.</param>
                /// <returns>Formatted message.</returns>
                public string Describe(int first, int second, int third)
                {
                    return Invariant($"first={first}, " + $"second={second}, " + $"third={third}, " + $"sum={first + second + third}, " + $"double={(first + second + third) * 2}");
                }
            }
            """;

        (string formatted, bool changed) = await CodeFixTestHelper.FormatFixAllAsync(source);
        ImmutableArray<Diagnostic> diagnostics = await CodeFixTestHelper.GetAllDiagnosticsAsync(
            formatted,
            _GlobalUsings);

        await Assert.That(changed).IsTrue();
        await Assert.That(diagnostics.Length).IsEqualTo(0);
    }
}
