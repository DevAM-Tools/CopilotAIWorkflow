// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CSharpStyleChecker.CodeFixes;
using CSharpStyleChecker.CodeFixes.Helpers;
using CSharpStyleChecker.Tests.Helpers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace CSharpStyleChecker.Tests.CodeFixes;

/// <summary>Tests for <see cref="LineLengthCodeFixProvider"/>, <see cref="LineLengthFixAllProvider"/>, and wrapping helpers.</summary>
public sealed class LineLengthCodeFixProviderTests
{
    private const string _GlobalUsings = """
        global using System;
        global using System.Collections.Generic;
        global using System.Globalization;
        global using static InvariantStringHelper.InvariantText;
        """;

    [Test, Property("Card", "TEST-STYLE-WRAP-LISTS")]
    public async Task WrapListsFormatsAllListKindsAndPreservesTrailingComment()
    {
        const string source = """
            namespace Sample;

            /// <summary>Custom attribute for testing overlong attribute argument lists.</summary>
            [AttributeUsage(AttributeTargets.Method)]
            public sealed class TagAttribute : Attribute
            {
                /// <summary>Creates a tag attribute.</summary>
                /// <param name="first">First.</param>
                /// <param name="second">Second.</param>
                /// <param name="third">Third.</param>
                /// <param name="fourth">Fourth.</param>
                public TagAttribute(int first, int second, int third, int fourth)
                {
                    _ = first + second + third + fourth;
                }
            }

            /// <summary>List wrapping fixture.</summary>
            public sealed class ListFixture
            {
                /// <summary>First property.</summary>
                public int FirstProperty { get; init; }

                /// <summary>Second property.</summary>
                public int SecondProperty { get; init; }

                /// <summary>Third property.</summary>
                public int ThirdProperty { get; init; }

                /// <summary>Fourth property.</summary>
                public int FourthProperty { get; init; }

                /// <summary>Creates a fixture with four parameters.</summary>
                /// <param name="firstConstructorParam">First.</param>
                /// <param name="secondConstructorParam">Second.</param>
                /// <param name="thirdConstructorParam">Third.</param>
                /// <param name="fourthConstructorParam">Fourth.</param>
                public ListFixture(int firstConstructorParam, int secondConstructorParam, int thirdConstructorParam, int fourthConstructorParam)
                {
                    FirstProperty = firstConstructorParam;
                    SecondProperty = secondConstructorParam;
                    ThirdProperty = thirdConstructorParam;
                    FourthProperty = fourthConstructorParam;
                }

                /// <summary>Accepts many parameters.</summary>
                /// <param name="firstParameterName">First.</param>
                /// <param name="secondParameterName">Second.</param>
                /// <param name="thirdParameterName">Third.</param>
                /// <param name="fourthParameterName">Fourth.</param>
                /// <returns>Combined value.</returns>
                [Tag(first: 10000000 + 1, second: 20000000 + 2, third: 30000000 + 3, fourth: 40000000 + 4)]
                public int CombineValues(int firstParameterName, int secondParameterName, int thirdParameterName, int fourthParameterName)
                {
                    int sum = CombineValues(firstParameterName + 1, secondParameterName + 2, thirdParameterName + 3, fourthParameterName + 4); // keep
                    (int FirstItem, int SecondItem, int ThirdItem, int FourthItem) tuple = (firstParameterName + 10, secondParameterName + 20, thirdParameterName + 30, fourthParameterName + 40);
                    List<int> items = [firstParameterName, secondParameterName, thirdParameterName, fourthParameterName, firstParameterName, secondParameterName];
                    ListFixture copy = new(1, 2, 3, 4) { FirstProperty = firstParameterName + 1, SecondProperty = secondParameterName + 2, ThirdProperty = thirdParameterName + 3, FourthProperty = fourthParameterName + 4 };
                    return sum + tuple.FirstItem + items[0] + copy.FirstProperty;
                }
            }
            """;

        (string formatted, bool changed) = await CodeFixTestHelper.FormatFixAllAsync(source);
        ImmutableArray<Diagnostic> diagnostics = await CodeFixTestHelper.GetAllDiagnosticsAsync(
            formatted,
            _GlobalUsings);

        await Assert.That(changed).IsTrue();
        await Assert.That(formatted).Contains("// keep");
        await Assert.That(diagnostics.Length).IsEqualTo(0);
    }

    [Test, Property("Card", "TEST-STYLE-WRAP-EXPRESSIONS")]
    public async Task WrapExpressionsFormatsChainsOperatorsConditionalSwitchAndConstraintsCleanly()
    {
        const string source = """
            namespace Sample;

            /// <summary>First contract.</summary>
            public interface IFirstContract { }

            /// <summary>Second contract.</summary>
            public interface ISecondContract { }

            /// <summary>Third contract.</summary>
            public interface IThirdContract { }

            /// <summary>Fourth contract.</summary>
            public interface IFourthContract { }

            /// <summary>Expression wrapping fixture.</summary>
            /// <typeparam name="TFirst">First type.</typeparam>
            /// <typeparam name="TSecond">Second type.</typeparam>
            public sealed class ExpressionFixture<TFirst, TSecond> : IFirstContract, ISecondContract, IThirdContract where TFirst : class, IFirstContract, ISecondContract, IThirdContract, IFourthContract where TSecond : class, ISecondContract
            {
                private string? _CachedValue;

                /// <summary>Evaluates a nested conditional return.</summary>
                /// <param name="firstCondition">First condition.</param>
                /// <param name="secondCondition">Second condition.</param>
                /// <param name="alphaValue">Alpha.</param>
                /// <param name="betaValue">Beta.</param>
                /// <param name="gammaValue">Gamma.</param>
                /// <returns>Chosen integer.</returns>
                public int PickValue(bool firstCondition, bool secondCondition, int alphaValue, int betaValue, int gammaValue)
                {
                    int assignedValue = alphaValue + betaValue + gammaValue + 1000000 + 2000000 + 3000000 + 4000000 + 5000000;
                    assignedValue += _ComputeZeroArgumentHelperMethodNameWithLongIdentifierForCompoundAssignmentOperatorCheckValueText();
                    return firstCondition ? alphaValue + assignedValue : secondCondition ? betaValue + gammaValue + 1000 : alphaValue - betaValue + gammaValue + 2000;
                }

                /// <summary>Wraps a return statement whose expression has no inner break points.</summary>
                /// <param name="flag">Condition.</param>
                /// <returns>Result integer.</returns>
                public int ReturnSingleCall(bool flag)
                {
                    if (flag)
                    {
                        return _ComputeZeroArgumentHelperMethodNameWhoseLengthAloneFitsOnlyWhenReturnBreaksOntoItsOwnLineClearlyText();
                    }

                    return 0;
                }

                /// <summary>Chains null-conditional member lookups without tearing the null-conditional operator.</summary>
                /// <param name="input">Optional text.</param>
                /// <returns>Normalized string.</returns>
                public string NullConditionalChain(string? input)
                {
                    string? inputWithDescriptiveLongLocalVariableNameForNullConditionalAccessWrapCheck = input;
                    string? normalized = inputWithDescriptiveLongLocalVariableNameForNullConditionalAccessWrapCheck?.ToUpperInvariant();
                    return normalized
                        ?? string.Empty;
                }

                /// <summary>Evaluates a short-left null-coalescing expression body cleanly under CSC006.</summary>
                /// <param name="preferred">Optional preferred value.</param>
                /// <param name="count">Count.</param>
                /// <returns>Resolved string.</returns>
                public string ResolvePreferred(string? preferred, int count) => preferred ?? Invariant($"a={count + 1000}, " + $"b={count + 2000}, " + $"c={count + 3000}");

                /// <summary>Evaluates a null-coalescing assignment return cleanly under CSC006.</summary>
                /// <param name="firstArg">First argument.</param>
                /// <param name="secondArg">Second argument.</param>
                /// <returns>Cached value.</returns>
                public string GetOrCreateCached(int firstArg, int secondArg)
                {
                    return _CachedValue ??= _FormatTwoIntegersWithLongMethodName(firstArg + 10000000, secondArg + 20000000, firstArg + secondArg + 30000000);
                }

                /// <summary>Evaluates a switch expression.</summary>
                /// <param name="code">Input code.</param>
                /// <returns>Mapped code.</returns>
                public int MapCode(int code)
                {
                    return code switch { 1 => 1000000 + 1, 2 => 2000000 + 2, 3 => 3000000 + 3, 4 => 4000000 + 4, 5 => 5000000 + 5, _ => 6000000 + 6 };
                }

                /// <summary>Formats joined invariant segments and chains.</summary>
                /// <param name="first">First text.</param>
                /// <param name="second">Second text.</param>
                /// <param name="count">Count.</param>
                /// <returns>Normalized string.</returns>
                public string FormatChain(string? first, string second, int count) => first?.Trim().ToUpperInvariant().Replace("A", "B") ?? Invariant($"a={count + second.Length + 1000}, " + $"b={count + second.Length + 2000}, " + $"c={count + second.Length + 3000}, " + $"d={count + second.Length + 4000}");

                private int _ComputeZeroArgumentHelperMethodNameWithLongIdentifierForCompoundAssignmentOperatorCheckValueText()
                {
                    return 1;
                }

                private int _ComputeZeroArgumentHelperMethodNameWhoseLengthAloneFitsOnlyWhenReturnBreaksOntoItsOwnLineClearlyText()
                {
                    return 1;
                }

                private static string _FormatTwoIntegersWithLongMethodName(int first, int second, int third) => Invariant($"{first}:{second}:{third}");
            }
            """;

        (string formatted, bool changed) = await CodeFixTestHelper.FormatFixAllAsync(source);
        ImmutableArray<Diagnostic> diagnostics = await CodeFixTestHelper.GetAllDiagnosticsAsync(
            formatted,
            _GlobalUsings);
        string normalized = formatted.Replace("\r\n", "\n", StringComparison.Ordinal);

        await Assert.That(changed).IsTrue();
        await Assert.That(normalized).Contains("code switch\n        {\n");
        await Assert.That(normalized).Contains("\n            ? ");
        await Assert.That(normalized).Contains("\n            : ");
        await Assert.That(normalized).Contains("\n            + $\"c=");
        await Assert.That(normalized).Contains("\n            ?.ToUpperInvariant()");
        await Assert.That(normalized).DoesNotContain("?\n            .");
        await Assert.That(normalized).Contains("assignedValue +=\n            _ComputeZeroArgumentHelperMethodName");
        await Assert.That(normalized).Contains("            return\n                _ComputeZeroArgumentHelperMethodName");
        await Assert.That(normalized).Contains("\n        ?? Invariant(");
        await Assert.That(normalized).Contains("return _CachedValue ??=\n            _FormatTwoIntegersWithLongMethodName(");
        await Assert.That(diagnostics.Length).IsEqualTo(0);
    }

    [Test, Property("Card", "TEST-STYLE-WRAP-MULTIPASS")]
    public async Task WrapMultiPassConverges280CharLineInOneRunAndIsIdempotent()
    {
        const string zeroViolations = """
            namespace Sample;

            /// <summary>Already short.</summary>
            public sealed class CleanClass
            {
                /// <summary>Returns one.</summary>
                /// <returns>One.</returns>
                public int Value() => 1;
            }
            """;

        const string oneViolation = """
            namespace Sample;

            /// <summary>One long line.</summary>
            public sealed class SingleLongClass
            {
                /// <summary>Sums numbers.</summary>
                /// <param name="a">A.</param>
                /// <returns>Sum.</returns>
                public int Sum(int a) => a + 1000000 + 2000000 + 3000000 + 4000000 + 5000000 + 6000000 + 7000000 + 8000000 + 9000000 + 10000000;
            }
            """;

        const string twoViolationsWith280CharLine = """
            namespace Sample;

            /// <summary>Two long lines including a 280-char chain.</summary>
            public sealed class MultiPassClass
            {
                /// <summary>Long sum.</summary>
                /// <param name="v">Seed.</param>
                /// <returns>Result.</returns>
                public int LongSum(int v)
                {
                    int first = v + 1000000 + 2000000 + 3000000 + 4000000 + 5000000 + 6000000 + 7000000 + 8000000 + 9000000 + 10000000 + 11000000 + 12000000 + 13000000 + 14000000 + 15000000 + 16000000 + 17000000 + 18000000 + 19000000 + 20000000 + 21000000 + 22000000 + 23000000 + 24000000;
                    int second = first + 1000000 + 2000000 + 3000000 + 4000000 + 5000000 + 6000000 + 7000000 + 8000000 + 9000000 + 10000000;
                    return second;
                }
            }
            """;

        (string zeroFormatted, bool zeroChanged) = await CodeFixTestHelper.FormatFixAllAsync(zeroViolations);
        (string oneFormatted, bool oneChanged) = await CodeFixTestHelper.FormatFixAllAsync(oneViolation);
        (string multiFormatted, bool multiChanged) = await CodeFixTestHelper.FormatFixAllAsync(twoViolationsWith280CharLine);
        (string secondPassFormatted, bool secondPassChanged) = await CodeFixTestHelper.FormatFixAllAsync(multiFormatted);
        ImmutableArray<Diagnostic> diagnostics = await CodeFixTestHelper.GetAllDiagnosticsAsync(
            multiFormatted,
            _GlobalUsings);

        await Assert.That(zeroChanged).IsFalse();
        await Assert.That(zeroFormatted).IsEqualTo(zeroViolations);
        await Assert.That(oneChanged).IsTrue();
        await Assert.That(oneFormatted.Length).IsGreaterThan(oneViolation.Length);
        await Assert.That(multiChanged).IsTrue();
        await Assert.That(secondPassChanged).IsFalse();
        await Assert.That(secondPassFormatted).IsEqualTo(multiFormatted);
        await Assert.That(diagnostics.Length).IsEqualTo(0);
    }

    [Test, Property("Card", "TEST-STYLE-WRAP-COMMENTS")]
    public async Task WrapCommentsWrapsStandaloneXmlAndSlashCommentsWhileProtectingMarkup()
    {
        const string source = """
            namespace Sample;

            /// <summary>Processes an incoming <see cref="Dictionary{TKey, TValue}"/> mapping where <c>x => y</c> transforms entries <!-- keep intact --> per [style guide](https://example.com/guide) without allocating buffers.</summary>
            public sealed class CommentFixture
            {
                /// <summary>Runs the operation.</summary>
                /// <param name="inputValue">Represents the caller-provided value described with enough prose words and inline <see cref="string"/> links to exceed one hundred twenty visible characters cleanly.</param>
                public void Run(string inputValue)
                {
                    // This standalone prose comment explains why the validation check executes before downstream state mutation and crosses the 120 character threshold cleanly.
                    _ = inputValue.Length;
                }
            }
            """;

        (string formatted, bool changed) = await CodeFixTestHelper.FormatFixAllAsync(source);
        ImmutableArray<Diagnostic> diagnostics = await CodeFixTestHelper.GetAllDiagnosticsAsync(
            formatted,
            _GlobalUsings);

        await Assert.That(changed).IsTrue();
        await Assert.That(formatted).Contains("<see cref=\"Dictionary{TKey, TValue}\"/>");
        await Assert.That(formatted).Contains("<c>x => y</c>");
        await Assert.That(formatted).Contains("<!-- keep intact -->");
        await Assert.That(formatted).Contains("[style guide](https://example.com/guide)");
        await Assert.That(diagnostics.Length).IsEqualTo(0);
    }

    [Test, Property("Card", "TEST-STYLE-PRESERVE-UNSAFE")]
    public async Task PreserveUnsafeLeavesLiteralsHolesBlockCommentsStructuredCommentsDirectivesEmptyParensAndErrorsUntouched()
    {
        string maskedLiteral = new('a', 200);
        string longIdentifier = new('x', 135);
        string source = $$$""""
            namespace Sample;

            public sealed class UnsafeFixture
            {
                /*
                 * This multi-line block comment exceeds one hundred twenty visible characters and must remain byte-for-byte untouched by the formatter.
                 */
                /// <summary><code>int x = 1 + 2 + 3 + 4 + 5 + 6 + 7 + 8 + 9 + 10 + 11 + 12 + 13 + 14 + 15 + 16 + 17 + 18 + 19 + 20 + 21;</code></summary>
                /// <remarks>
                /// | ColumnOneName | ColumnTwoName | ColumnThreeName | ColumnFourName | ColumnFiveName | ColumnSixName | ColumnSevenName |
                /// - Bullet item with enough words to exceed the one hundred twenty character limit while starting with a list marker.
                /// Sync: README.md § Options table with a deliberately long cross-reference description exceeding one hundred twenty characters.
                /// </remarks>
                public string RegularMasked = "{{{maskedLiteral}}}";
                public string RawMasked = """{{{maskedLiteral}}}""";
                public string InterpolatedMasked = $"{{{maskedLiteral}}}";
                public string {{{longIdentifier}}};

                public string M(bool ok, int[] items)
                {
                    if (ok) // Trailing comment on a short control header exceeding one hundred twenty visible characters must never detach above the brace.
                    {
                        return $$"""prefix {{items.Where(x => { if (x > 0 && x < 100 && x != 50 && x != 60 && x != 70 && x != 80) return true; return false; }).Count()}}""";
                    }
            #if VERY_LONG_PREPROCESSOR_SYMBOL_ONE || VERY_LONG_PREPROCESSOR_SYMBOL_TWO || VERY_LONG_PREPROCESSOR_SYMBOL_THREE || VERY_LONG_PREPROCESSOR_SYMBOL_FOUR
                    int disabledCode = 1 + 2 + 3 + 4 + 5 + 6 + 7 + 8 + 9 + 10 + 11 + 12 + 13 + 14 + 15 + 16 + 17 + 18 + 19 + 20 + 21 + 22 + 23 + 24 + 25;
            #endif
                    VeryLongReceiverIdentifierPrefixThatExceedsOneHundredTwentyCharactersEvenBeforeCallingEmptyMethodNameWithoutAnyArgs();
                    int[] emptyItems =
                        []; // Trailing comment exceeding one hundred twenty visible characters on an empty collection expression line.
                    _ = emptyItems.Length;
                    return string.Empty;
                }

                private static void VeryLongReceiverIdentifierPrefixThatExceedsOneHundredTwentyCharactersEvenBeforeCallingEmptyMethodNameWithoutAnyArgs()
                {
                }
            }
            """";

        (string formatted, bool changed) = await CodeFixTestHelper.FormatFixAllAsync(source);
        await Assert.That(changed).IsFalse();
        await Assert.That(formatted).IsEqualTo(source);

        (string singleFormatted, int singleActions) = await CodeFixTestHelper.FormatSingleFixAsync(source);
        await Assert.That(singleActions).IsEqualTo(0);
        await Assert.That(singleFormatted).IsEqualTo(source);

        // #line file stays untouched.
        const string hashLineSource = """
            #line 10 "Generated.cs"
            namespace Sample;
            public sealed class HashLineClass
            {
                public int M(int a) => a + 1000000 + 2000000 + 3000000 + 4000000 + 5000000 + 6000000 + 7000000 + 8000000 + 9000000 + 10000000;
            }
            """;
        (string hashLineFormatted, bool hashLineChanged) = await CodeFixTestHelper.FormatFixAllAsync(hashLineSource);
        await Assert.That(hashLineChanged).IsFalse();
        await Assert.That(hashLineFormatted).IsEqualTo(hashLineSource);

        // Deeply indented line under tiny width (10) where splitting cannot shrink maximum visible length stays untouched.
        const string tinyWidthSource = """
            namespace Sample;
            public sealed class TinyWidth
            {
                public int M()
                {
                    if (true)
                    {
                        return 1 + 2;
                    }
                }
            }
            """;
        (string tinyFormatted, bool tinyChanged) = await CodeFixTestHelper.FormatFixAllAsync(tinyWidthSource, maxLineLength: "10");
        await Assert.That(tinyChanged).IsFalse();
        await Assert.That(tinyFormatted).IsEqualTo(tinyWidthSource);

        // Broken C# syntax tree stays untouched.
        const string brokenSyntaxSource = """
            namespace Sample;
            public sealed class Broken
            {
                public int M(int a) => a + 1000000 + 2000000 + 3000000 + 4000000 + 5000000 + 6000000 + 7000000 + 8000000 + 9000000 + 10000000
            }
            """;
        (string brokenFormatted, int brokenActions) = await CodeFixTestHelper.FormatSingleFixAsync(brokenSyntaxSource);
        await Assert.That(brokenActions).IsEqualTo(0);
        await Assert.That(brokenFormatted).IsEqualTo(brokenSyntaxSource);
    }

    [Test, Property("Card", "TEST-STYLE-SEMANTIC-EQUIVALENCE")]
    public async Task SemanticEquivalenceProvesIdenticalAstTokensCilAndRejectsFaultedCandidates()
    {
        const string source = """
            namespace Sample;

            /// <summary>Composite fixture with <see cref="string"/> and <c>a => b</c> prose exceeding one hundred twenty visible characters cleanly.</summary>
            public sealed class EquivalenceFixture
            {
                /// <summary>Computes a deterministic value from inputs.</summary>
                /// <param name="firstValue">First integer.</param>
                /// <param name="secondValue">Second integer.</param>
                /// <param name="thirdValue">Third integer.</param>
                /// <param name="flag">Selection flag.</param>
                /// <returns>Computed integer.</returns>
                public int Compute(int firstValue, int secondValue, int thirdValue, bool flag)
                {
                    // Standalone comment explaining the arithmetic formula and deliberately crossing the 120 character line width boundary.
                    int combined = firstValue + secondValue + thirdValue + 1000000 + 2000000 + 3000000 + 4000000 + 5000000 + 6000000;
                    int mapped = combined switch { 0 => 1000000 + 1, 1 => 2000000 + 2, 2 => 3000000 + 3, _ => 4000000 + combined };
                    return flag ? mapped + firstValue + secondValue + thirdValue + 100 : mapped - firstValue - secondValue - thirdValue - 200;
                }
            }
            """;

        (string formatted, bool changed) = await CodeFixTestHelper.FormatFixAllAsync(source);
        await Assert.That(changed).IsTrue();

        SyntaxTree origTree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Preview, DocumentationMode.Diagnose));
        SyntaxTree candTree = CSharpSyntaxTree.ParseText(formatted, new CSharpParseOptions(LanguageVersion.Preview, DocumentationMode.Diagnose));

        await Assert.That(PostWrapValidator.IsSafeTransformation(origTree, candTree, CancellationToken.None)).IsTrue();
        await Assert.That(SyntaxFactory.AreEquivalent(origTree.GetRoot(), candTree.GetRoot(), topLevel: false)).IsTrue();

        IReadOnlyDictionary<string, byte[]> origIl = CodeFixTestHelper.EmitMethodIlMap(source, _GlobalUsings);
        IReadOnlyDictionary<string, byte[]> formattedIl = CodeFixTestHelper.EmitMethodIlMap(formatted, _GlobalUsings);
        await Assert.That(formattedIl.Count).IsEqualTo(origIl.Count);
        foreach (KeyValuePair<string, byte[]> entry in origIl)
        {
            await Assert.That(formattedIl.ContainsKey(entry.Key)).IsTrue();
            await Assert.That(formattedIl[entry.Key].SequenceEqual(entry.Value)).IsTrue();
        }

        // Fault injection: PostWrapValidator must reject every mutation class fail-closed.
        const string baseline = """
            namespace Sample;
            /// <summary>Reads <see cref="string"/> safely.</summary>
            public sealed class FaultTarget
            {
                public int Calc(int a, int b, int c)
                {
                    // Keep every word intact.
                    string label = "hello";
            #if FALSE
                    int hidden = 1;
            #endif
                    return a + b * c + label.Length;
                }
            }
            """;
        SyntaxTree baseTree = CSharpSyntaxTree.ParseText(baseline, new CSharpParseOptions(LanguageVersion.Preview, DocumentationMode.Diagnose));

        string[] faultedVariants =
        [
            baseline.Replace("\"hello\"", "\"hell0\"", StringComparison.Ordinal),
            baseline.Replace("a + b * c", "a + b", StringComparison.Ordinal),
            baseline.Replace("a + b * c", "(a + b) * c", StringComparison.Ordinal),
            baseline.Replace("<see cref=\"string\"/>", "<see cref=\"string\"", StringComparison.Ordinal),
            baseline.Replace("int hidden = 1;", "int hidden = 2;", StringComparison.Ordinal),
            baseline.Replace("Keep every word intact.", "Keep word intact.", StringComparison.Ordinal),
        ];

        foreach (string variant in faultedVariants)
        {
            SyntaxTree variantTree = CSharpSyntaxTree.ParseText(variant, new CSharpParseOptions(LanguageVersion.Preview, DocumentationMode.Diagnose));
            await Assert.That(PostWrapValidator.IsSafeTransformation(baseTree, variantTree, CancellationToken.None)).IsFalse();
        }
    }

    [Test, Property("Card", "TEST-STYLE-BOUNDARY-WIDTH")]
    public async Task BoundaryWidthHonorsDefault120Custom80InvalidFallbackAndLineEndings()
    {
        // Exact 120 chars vs 121 chars at default limit (valid C# identifiers so no CS1021 literal overflow occurs).
        string prefix = "    public int M(int a) => a + ";
        string id45 = new('b', 45);
        string id40 = new('c', 40);
        string id41 = new('d', 41);
        string id22 = new('e', 22);
        string id23 = new('f', 23);
        string line120 = prefix + id45 + " + " + id40 + ";";
        string source120 = "namespace N;\npublic sealed class C\n{\n    int " + id45 + ", " + id40 + ";\n" + line120 + "\n}\n";
        await Assert.That(line120.Length).IsEqualTo(120);
        (_, int actions120) = await CodeFixTestHelper.FormatSingleFixAsync(source120);
        await Assert.That(actions120).IsEqualTo(0);

        string line121 = prefix + id45 + " + " + id41 + ";";
        await Assert.That(line121.Length).IsEqualTo(121);
        string source121Lf = "namespace N;\npublic sealed class C\n{\n    int " + id45 + ", " + id41 + ";\n" + line121 + "\n}\n";
        (string formatted121Lf, bool changed121Lf) = await CodeFixTestHelper.FormatFixAllAsync(source121Lf);
        await Assert.That(changed121Lf).IsTrue();
        await Assert.That(formatted121Lf).DoesNotContain("\r\n");

        string source121Crlf = source121Lf.Replace("\n", "\r\n", StringComparison.Ordinal);
        (string formatted121Crlf, bool changed121Crlf) = await CodeFixTestHelper.FormatFixAllAsync(source121Crlf);
        await Assert.That(changed121Crlf).IsTrue();
        await Assert.That(formatted121Crlf.Replace("\r\n", string.Empty, StringComparison.Ordinal)).DoesNotContain("\n");

        // Custom width 80: exact 80 untouched, 81 wrapped to <= 80.
        string line80 = prefix + id22 + " + " + id23 + ";";
        await Assert.That(line80.Length).IsEqualTo(80);
        string source80 = "namespace N;\npublic sealed class C\n{\n    int " + id22 + ", " + id23 + ";\n" + line80 + "\n}\n";
        (_, int actions80) = await CodeFixTestHelper.FormatSingleFixAsync(source80, maxLineLength: "80");
        await Assert.That(actions80).IsEqualTo(0);

        string id24 = new('g', 24);
        string line81 = prefix + id22 + " + " + id24 + ";";
        await Assert.That(line81.Length).IsEqualTo(81);
        string source81 = "namespace N;\npublic sealed class C\n{\n    int " + id22 + ", " + id24 + ";\n" + line81 + "\n}\n";
        (string formatted81, bool changed81) = await CodeFixTestHelper.FormatFixAllAsync(source81, maxLineLength: "80");
        await Assert.That(changed81).IsTrue();
        foreach (string line in formatted81.Split('\n'))
        {
            await Assert.That(line.Length).IsLessThanOrEqualTo(80);
        }

        // Invalid editorconfig values fall back to 120.
        foreach (string invalid in new[] { "0", "-5", "not-a-number" })
        {
            (_, int actionsInvalid) = await CodeFixTestHelper.FormatSingleFixAsync(source120, maxLineLength: invalid);
            await Assert.That(actionsInvalid).IsEqualTo(0);
        }
    }

    [Test, Property("Card", "TEST-STYLE-CONCURRENT-FORMAT")]
    public async Task ConcurrentFormatAcrossSixteenDocumentsMatchesSequentialBaseline()
    {
        LineLengthCodeFixProvider sharedProvider = new();
        string[] inputs = new string[16];
        string[] baseline = new string[16];

        for (int i = 0; i < inputs.Length; i++)
        {
            inputs[i] = $$"""
                namespace Sample{{i}};

                /// <summary>Document {{i}} description with enough words to exceed the one hundred twenty visible character width cleanly.</summary>
                public sealed class Doc{{i}}
                {
                    public int Compute{{i}}(int a, int b) => a + b + {{i}} + 1000000 + 2000000 + 3000000 + 4000000 + 5000000 + 6000000 + 7000000 + 8000000;
                }
                """;
            (string formatted, _) = await CodeFixTestHelper.FormatFixAllAsync(inputs[i], provider: sharedProvider);
            baseline[i] = formatted;
        }

        for (int round = 0; round < 3; round++)
        {
            Task<(string Formatted, bool Changed)>[] tasks = new Task<(string Formatted, bool Changed)>[inputs.Length];
            for (int i = 0; i < inputs.Length; i++)
            {
                string input = inputs[i];
                tasks[i] = Task.Run(() => CodeFixTestHelper.FormatFixAllAsync(input, provider: sharedProvider));
            }

            (string Formatted, bool Changed)[] results = await Task.WhenAll(tasks);
            for (int i = 0; i < results.Length; i++)
            {
                await Assert.That(results[i].Changed).IsTrue();
                await Assert.That(results[i].Formatted).IsEqualTo(baseline[i]);
            }
        }
    }

    [Test]
    public async Task FixAllProviderRejectsNullContextAndFormatsProjectAndSolutionScopes()
    {
        LineLengthCodeFixProvider provider = new();
        FixAllProvider fixAll = provider.GetFixAllProvider();

        await Assert.That(async () => await fixAll.GetFixAsync(null!)).Throws<ArgumentNullException>();

        const string longFileA = """
            namespace A;
            public sealed class ClassA
            {
                public int M(int a) => a + 1000000 + 2000000 + 3000000 + 4000000 + 5000000 + 6000000 + 7000000 + 8000000 + 9000000 + 10000000;
            }
            """;
        const string longFileB = """
            namespace B;
            public sealed class ClassB
            {
                public int M(int b) => b + 1000000 + 2000000 + 3000000 + 4000000 + 5000000 + 6000000 + 7000000 + 8000000 + 9000000 + 10000000;
            }
            """;

        IReadOnlyDictionary<string, string> projectResults = await CodeFixTestHelper.FormatMultiProjectFixAllAsync(
            new[]
            {
                ("ProjA", "A1.cs", longFileA),
                ("ProjA", "A2.cs", longFileB),
                ("ProjB", "B1.cs", longFileB),
            },
            FixAllScope.Project);

        await Assert.That(projectResults["ProjA/A1.cs"]).IsNotEqualTo(longFileA);
        await Assert.That(projectResults["ProjA/A2.cs"]).IsNotEqualTo(longFileB);
        await Assert.That(projectResults["ProjB/B1.cs"]).IsEqualTo(longFileB);

        IReadOnlyDictionary<string, string> solutionResults = await CodeFixTestHelper.FormatMultiProjectFixAllAsync(
            new[]
            {
                ("ProjA", "A1.cs", longFileA),
                ("ProjB", "B1.cs", longFileB),
            },
            FixAllScope.Solution);

        await Assert.That(solutionResults["ProjA/A1.cs"]).IsNotEqualTo(longFileA);
        await Assert.That(solutionResults["ProjB/B1.cs"]).IsNotEqualTo(longFileB);
    }

    [Test]
    public async Task LineLengthConfigAndWrapperGuardsHandleEdgeInputs()
    {
        await Assert.That(LineLengthConfig.GetMaxLineLength(null)).IsEqualTo(120);
        await Assert.That(LineLengthConfig.DetectNewLine(SourceText.From("single line"), 0)).IsEqualTo("\r\n");
        await Assert.That(LineLengthConfig.DetectNewLine(SourceText.From("a\rb\r"), 0)).IsEqualTo("\r");
        await Assert.That(LineLengthConfig.DetectNewLine(SourceText.From("a\nb"), 99)).IsEqualTo("\n");

        SyntaxTree tree = CSharpSyntaxTree.ParseText("class C { }");
        SourceText text = tree.GetText();
        await Assert.That(LineWrapper.TryWrapSingleLineMultiPass(tree, text, -1, 120, CancellationToken.None, out _))
            .IsFalse();
        await Assert.That(LineWrapper.TryWrapSingleLineMultiPass(tree, text, 99, 120, CancellationToken.None, out _))
            .IsFalse();

        // Four-slash banners and numbered lists stay untouched.
        const string specialComments = """
            namespace Sample;
            //// Banner comment exceeding one hundred twenty visible characters with four leading slashes must remain untouched cleanly.
            // 1. Numbered list comment exceeding one hundred twenty visible characters must remain untouched so indentation stays aligned.
            public sealed class SpecialComments { }
            """;
        (string formatted, bool changed) = await CodeFixTestHelper.FormatFixAllAsync(specialComments);
        await Assert.That(changed).IsFalse();
        await Assert.That(formatted).IsEqualTo(specialComments);
    }

    [Test]
    public async Task RegisterCodeFixesIgnoresOtherDiagnosticIdsAndDeduplicatesSameLine()
    {
        const string source = """
            namespace Sample;
            public sealed class SingleFixFixture
            {
                public int M(int a) => a + 1000000 + 2000000 + 3000000 + 4000000 + 5000000 + 6000000 + 7000000 + 8000000 + 9000000 + 10000000;
            }
            """;

        using AdhocWorkspace workspace = new();
        ProjectId projectId = ProjectId.CreateNewId();
        DocumentId documentId = DocumentId.CreateNewId(projectId, "Test.cs");
        Solution solution = workspace.CurrentSolution
            .AddProject(projectId, "TestProj", "TestProj", LanguageNames.CSharp)
            .AddDocument(documentId, "Test.cs", SourceText.From(source));
        workspace.TryApplyChanges(solution);

        Microsoft.CodeAnalysis.Document document = workspace.CurrentSolution.GetDocument(documentId)!;
        SyntaxTree? tree = await document.GetSyntaxTreeAsync();
        SourceText text = await document.GetTextAsync();
        TextLine overlongLine = text.Lines[3];

        Diagnostic unrelated = Diagnostic.Create(
            new DiagnosticDescriptor("CSC002", "T", "M", "Style", DiagnosticSeverity.Error, true),
            Location.Create(tree!, overlongLine.Span));
        Diagnostic firstCsc001 = Diagnostic.Create(
            new DiagnosticDescriptor("CSC001", "T", "M", "Style", DiagnosticSeverity.Error, true),
            Location.Create(tree!, overlongLine.Span));
        Diagnostic duplicateSameLine = Diagnostic.Create(
            new DiagnosticDescriptor("CSC001", "T", "M", "Style", DiagnosticSeverity.Error, true),
            Location.Create(tree!, overlongLine.Span));

        int registeredCount = 0;
        LineLengthCodeFixProvider provider = new();
        CodeFixContext context = new(
            document,
            overlongLine.Span,
            ImmutableArray.Create(unrelated, firstCsc001, duplicateSameLine),
            (_, _) => registeredCount++,
            CancellationToken.None);

        await provider.RegisterCodeFixesAsync(context);
        await Assert.That(registeredCount).IsEqualTo(1);

        // default(CodeFixContext) and non-source / foreign-tree / out-of-range diagnostics register zero actions.
        await provider.RegisterCodeFixesAsync(default);

        Diagnostic locationNone = Diagnostic.Create(
            new DiagnosticDescriptor("CSC001", "T", "M", "Style", DiagnosticSeverity.Error, true),
            Location.None);
        int ignoredCount = 0;
        CodeFixContext locationNoneContext = new(
            document,
            new TextSpan(0, 0),
            ImmutableArray.Create(locationNone),
            (_, _) => ignoredCount++,
            CancellationToken.None);
        await provider.RegisterCodeFixesAsync(locationNoneContext);

        SyntaxTree foreignTree = CSharpSyntaxTree.ParseText("namespace Other; public sealed class O { }");
        Diagnostic foreignDiag = Diagnostic.Create(
            new DiagnosticDescriptor("CSC001", "T", "M", "Style", DiagnosticSeverity.Error, true),
            Location.Create(foreignTree, new TextSpan(0, 1)));
        CodeFixContext foreignTreeContext = new(
            document,
            new TextSpan(0, 1),
            ImmutableArray.Create(foreignDiag),
            (_, _) => ignoredCount++,
            CancellationToken.None);
        await provider.RegisterCodeFixesAsync(foreignTreeContext);
        await Assert.That(ignoredCount).IsEqualTo(0);

        // Single-fix CodeAction execution wraps a 280-char line across multiple passes to <= 120 chars.
        const string single280Source = """
            namespace Sample;
            public sealed class SingleMultiPass
            {
                public int LongSum(int v) => v + 1000000 + 2000000 + 3000000 + 4000000 + 5000000 + 6000000 + 7000000 + 8000000 + 9000000 + 10000000 + 11000000 + 12000000 + 13000000 + 14000000 + 15000000 + 16000000 + 17000000 + 18000000 + 19000000 + 20000000 + 21000000 + 22000000;
            }
            """;
        (string singleWrapped, int registeredSingle) = await CodeFixTestHelper.FormatSingleFixAsync(single280Source);
        await Assert.That(registeredSingle).IsEqualTo(1);
        await Assert.That(singleWrapped).IsNotEqualTo(single280Source);
        foreach (string line in singleWrapped.Split('\n'))
        {
            await Assert.That(line.TrimEnd('\r').Length).IsLessThanOrEqualTo(120);
        }
    }
}
