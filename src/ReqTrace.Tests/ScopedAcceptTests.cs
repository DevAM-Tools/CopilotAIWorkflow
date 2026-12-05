// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace ReqTrace.Tests;

/// <summary>Scoped accept, area/file selectors, rule C4, left-out listing, and closed-gap cleanup.</summary>
public sealed class ScopedAcceptTests
{
    [Test, Property("Card", "TEST-TRACE-SCOPED-ACCEPT")]
    public async Task ScopedAcceptRecordsOnlyScopeAndLeavesOtherLockLinesIntact()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-A-ONE", "The system shall export CSV.")
            + TraceWorkspace.Requirement("REQ-B-ONE", "The system shall import CSV."));
        workspace.WriteCards(
            TraceWorkspace.Card("TEST-A-ONE", "REQ-A-ONE")
            + TraceWorkspace.Card("TEST-B-ONE", "REQ-B-ONE"));
        workspace.Write(
            "tests/A.cs",
            TraceWorkspace.MarkedTest("TEST-A-ONE", "ExportCsv")
            + TraceWorkspace.MarkedTest("TEST-B-ONE", "ImportCsv"));
        workspace.Run("accept");

        string beforeLock = File.ReadAllText(Path.Join(workspace.Root, "spec", "trace.lock"));
        string beforeBLine = _LineFor(beforeLock, "REQ-B-ONE");

        // Reword A and B, and draft a third requirement C outside scope.
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-A-ONE", "The system shall export CSV and XLSX.")
            + TraceWorkspace.Requirement("REQ-A-NEW", "The system shall validate export names.")
            + TraceWorkspace.Requirement("REQ-B-ONE", "The system shall import JSON.")
            + TraceWorkspace.Requirement("REQ-C-DRAFT", "The system shall draft something."));
        workspace.Run("confirm", "TEST-A-ONE", "--note", "checked CSV and XLSX");

        (int exitCode, string output, string error) = workspace.Run(
            "accept",
            "--only",
            "REQ-A-ONE",
            "--only",
            "REQ-A-NEW",
            "--allow-gap",
            "the export page is not built yet");
        (_, string help, _) = workspace.Run("--help");

        string afterLock = File.ReadAllText(Path.Join(workspace.Root, "spec", "trace.lock"));
        string afterBLine = _LineFor(afterLock, "REQ-B-ONE");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(error).IsEmpty();
        await Assert.That(output).Contains("Accepted 2 entries (due).");
        await Assert.That(afterLock).Contains("The system shall export CSV and XLSX.");
        await Assert.That(afterLock).Contains("the export page is not built yet");
        await Assert.That(afterBLine).IsEqualTo(beforeBLine);
        await Assert.That(afterLock).DoesNotContain("REQ-C-DRAFT");
        await Assert.That(help).Contains("--only");
        await Assert.That(help).Contains("--planned");
        await Assert.That(help).Contains("due");
    }

    [Test, Property("Card", "TEST-TRACE-SCOPE-AREA")]
    public async Task AreaSelectorMatchesExactAreaTokenOnly()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-BASE-INIT"));
        workspace.WriteCards(TraceWorkspace.Card("TEST-BASE-INIT", "REQ-BASE-INIT"));
        workspace.Write("tests/Base.cs", TraceWorkspace.MarkedTest("TEST-BASE-INIT", "BaseInit"));
        workspace.Run("accept");

        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-BASE-INIT")
            + TraceWorkspace.Requirement("REQ-EXPORT-CSV")
            + TraceWorkspace.Requirement("REQ-EXPORTS-LIST")
            + TraceWorkspace.Requirement("REQ-IMPORT-CSV"));
        workspace.WriteCards(
            TraceWorkspace.Card("TEST-BASE-INIT", "REQ-BASE-INIT")
            + TraceWorkspace.Card("TEST-EXPORT-CSV", "REQ-EXPORT-CSV"));
        workspace.Write(
            "tests/Base.cs",
            TraceWorkspace.MarkedTest("TEST-BASE-INIT", "BaseInit")
            + TraceWorkspace.MarkedTest("TEST-EXPORT-CSV", "ExportCsv"));

        (int exitCode, string output, _) = workspace.Run("accept", "--only", "EXPORT");
        string lockText = File.ReadAllText(Path.Join(workspace.Root, "spec", "trace.lock"));

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(output).Contains("Accepted 2 entries (due).");
        await Assert.That(lockText).Contains("REQ-EXPORT-CSV");
        await Assert.That(lockText).Contains("TEST-EXPORT-CSV");
        await Assert.That(lockText).DoesNotContain("REQ-EXPORTS-LIST");
        await Assert.That(lockText).DoesNotContain("REQ-IMPORT-CSV");
    }

    [Test, Property("Card", "TEST-TRACE-SCOPE-FILE")]
    public async Task ScopeFileReadsSelectorsIgnoringBlankLinesAndCommentsAndRejectsBadFiles()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-CHARTS-BAR")
            + TraceWorkspace.Requirement("REQ-PROFILES-LOAD"));
        workspace.Run("accept", "--planned");

        workspace.Write("ids/profiles.txt", "\n# Packet IDs\n\n  PROFILES  \n");
        workspace.Write("ids/empty.txt", "# comment only\n   \n");
        workspace.Write("ids/nested.txt", "@ids/profiles.txt\n");

        (int dueExit, string dueOut, _) = workspace.Run("due", "--only", "@ids/profiles.txt");
        (int checkExit, string checkOut, _) = workspace.Run("check", "--only", "@ids/profiles.txt");
        (int reportExit, string reportOut, _) = workspace.Run("report", "--only", "@ids/profiles.txt");
        (int acceptExit, _, _) = workspace.Run(
            "accept",
            "--only",
            "@ids/profiles.txt",
            "--allow-gap",
            "profile loader is not built yet");
        (int missingExit, _, string missingErr) = workspace.Run("check", "--only", "@ids/missing.txt");
        (int emptyExit, _, string emptyErr) = workspace.Run("check", "--only", "@ids/empty.txt");
        (int dirExit, _, _) = workspace.Run("check", "--only", "@ids");
        (int nestedExit, _, string nestedErr) = workspace.Run("check", "--only", "@ids/nested.txt");

        await Assert.That(dueExit).IsEqualTo(0);
        await Assert.That(dueOut).Contains("Moved 1 entries to due.");
        await Assert.That(checkExit).IsEqualTo(1);
        await Assert.That(checkOut).Contains("REQ-PROFILES-LOAD has no active test card.");
        await Assert.That(reportExit).IsEqualTo(0);
        await Assert.That(reportOut).Contains("Scope: 1 accepted (0 planned · 1 due)");
        await Assert.That(acceptExit).IsEqualTo(0);
        await Assert.That(missingExit).IsEqualTo(2);
        await Assert.That(missingErr).Contains("Scope file not found");
        await Assert.That(emptyExit).IsEqualTo(2);
        await Assert.That(emptyErr).Contains("Scope file has no IDs or areas");
        await Assert.That(dirExit).IsEqualTo(2);
        await Assert.That(nestedExit).IsEqualTo(2);
        await Assert.That(nestedErr).Contains("Nested @file");
    }

    [Test, Property("Card", "TEST-TRACE-SCOPE-ERRORS")]
    public async Task OnlyScopeErrorsBlockScopedAccept()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-EXPORT-CSV", "Export CSV."), "export");
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-IMPORT-CSV", "Import CSV."), "import");
        workspace.WriteCards(TraceWorkspace.Card("TEST-EXPORT-CSV", "REQ-EXPORT-CSV"), "export");
        workspace.WriteCards(TraceWorkspace.Card("TEST-IMPORT-CSV", "REQ-IMPORT-CSV"), "import");
        workspace.Write(
            "tests/All.cs",
            TraceWorkspace.MarkedTest("TEST-EXPORT-CSV", "ExportCsv")
            + TraceWorkspace.MarkedTest("TEST-IMPORT-CSV", "ImportCsv"));
        workspace.Run("accept");

        // Stray line in unrelated import.md does not block accepting EXPORT.
        workspace.Write("spec/requirements/import.md", "### Area\n\nStray line.\n"
            + TraceWorkspace.Requirement("REQ-IMPORT-CSV", "Import CSV."));
        (int outsideStrayExit, string outsideStrayOut, _) = workspace.Run("accept", "--only", "EXPORT");

        await Assert.That(outsideStrayExit).IsEqualTo(0);
        await Assert.That(outsideStrayOut).Contains("Outside errors: 1 error");

        // Restore import.md; add stray line to export.md -> blocks EXPORT.
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-IMPORT-CSV", "Import CSV."), "import");
        workspace.Write("spec/requirements/export.md", "### Area\n\nStray in export.\n"
            + TraceWorkspace.Requirement("REQ-EXPORT-CSV", "Export CSV."));
        (int scopeStrayExit, string scopeStrayOut, _) = workspace.Run("accept", "--only", "EXPORT");

        await Assert.That(scopeStrayExit).IsEqualTo(1);
        await Assert.That(scopeStrayOut).Contains("F1");

        // Restore export.md; bad trace.ignore line -> blocks EXPORT.
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-EXPORT-CSV", "Export CSV."), "export");
        workspace.Write("spec/trace.ignore", "tests/fixtures\n");
        (int badIgnoreExit, string badIgnoreOut, _) = workspace.Run("accept", "--only", "EXPORT");

        await Assert.That(badIgnoreExit).IsEqualTo(1);
        await Assert.That(badIgnoreOut).Contains("L7");

        // Remove bad ignore; reword REQ-EXPORT-CSV without confirming TEST-EXPORT-CSV -> blocks REQ-EXPORT-CSV.
        workspace.Delete("spec/trace.ignore");
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-EXPORT-CSV", "Export CSV and TSV."), "export");
        (int unconfirmedExit, string unconfirmedOut, _) = workspace.Run("accept", "--only", "REQ-EXPORT-CSV");

        await Assert.That(unconfirmedExit).IsEqualTo(1);
        await Assert.That(unconfirmedOut).Contains("C3");
    }

    [Test, Property("Card", "TEST-TRACE-SCOPE-STALE-PROOF")]
    public async Task RuleC4RefusesScopeCardProvingNewOrChangedOutsideRequirement()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-A-ONE", "A original.")
            + TraceWorkspace.Requirement("REQ-B-ONE", "B original."));
        workspace.WriteCards(
            TraceWorkspace.Card("TEST-A-ONE", "REQ-A-ONE")
            + TraceWorkspace.Card("TEST-B-ONE", "REQ-B-ONE"));
        workspace.Write(
            "tests/All.cs",
            TraceWorkspace.MarkedTest("TEST-A-ONE", "TestA")
            + TraceWorkspace.MarkedTest("TEST-B-ONE", "TestB"));
        workspace.Run("accept");

        string beforeLock = File.ReadAllText(Path.Join(workspace.Root, "spec", "trace.lock"));

        // Reword outside requirement REQ-B-ONE and add a scope card proving it.
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-A-ONE", "A original.")
            + TraceWorkspace.Requirement("REQ-B-ONE", "B changed without approval."));
        workspace.WriteCards(
            TraceWorkspace.Card("TEST-A-ONE", "REQ-A-ONE")
            + TraceWorkspace.Card("TEST-B-ONE", "REQ-B-ONE")
            + TraceWorkspace.Card("TEST-A-TWO", "REQ-B-ONE"));
        workspace.Write(
            "tests/All.cs",
            TraceWorkspace.MarkedTest("TEST-A-ONE", "TestA")
            + TraceWorkspace.MarkedTest("TEST-B-ONE", "TestB")
            + TraceWorkspace.MarkedTest("TEST-A-TWO", "TestATwo"));

        (int exitCode, string output, _) = workspace.Run("accept", "--only", "TEST-A-TWO");
        string afterLock = File.ReadAllText(Path.Join(workspace.Root, "spec", "trace.lock"));

        await Assert.That(exitCode).IsEqualTo(1);
        await Assert.That(output).Contains("C4");
        await Assert.That(output).Contains("TEST-A-TWO");
        await Assert.That(output).Contains("REQ-B-ONE");
        await Assert.That(afterLock).IsEqualTo(beforeLock);
    }

    [Test, Property("Card", "TEST-TRACE-SCOPE-LEFT-OUT")]
    public async Task ScopedAcceptListsLeftOutEntriesWithChangeKindAndOutsideErrors()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-A-ONE", "A text.")
            + TraceWorkspace.Requirement("REQ-B-ONE", "B original.")
            + TraceWorkspace.Requirement("REQ-C-ONE", "C text."));
        workspace.WriteCards(
            TraceWorkspace.Card("TEST-A-ONE", "REQ-A-ONE")
            + TraceWorkspace.Card("TEST-B-ONE", "REQ-B-ONE")
            + TraceWorkspace.Card("TEST-C-ONE", "REQ-C-ONE"));
        workspace.Write(
            "tests/All.cs",
            TraceWorkspace.MarkedTest("TEST-A-ONE", "TestA")
            + TraceWorkspace.MarkedTest("TEST-B-ONE", "TestB")
            + TraceWorkspace.MarkedTest("TEST-C-ONE", "TestC1"));
        workspace.Run("accept");

        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-A-ONE", "A text.")
            + TraceWorkspace.Requirement("REQ-B-ONE", "B changed.")
            + TraceWorkspace.Requirement("REQ-B-TWO", "B brand new.")
            + TraceWorkspace.Requirement("REQ-C-ONE", "C text."));
        workspace.Write(
            "tests/All.cs",
            TraceWorkspace.MarkedTest("TEST-A-ONE", "TestA")
            + TraceWorkspace.MarkedTest("TEST-B-ONE", "TestB")
            + TraceWorkspace.MarkedTest("TEST-C-ONE", "TestC1")
            + TraceWorkspace.MarkedTest("TEST-C-ONE", "TestC2"));

        (int exitCode, string output, _) = workspace.Run("accept", "--only", "REQ-A-ONE");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(output).Contains("Accepted 1 entries (due).");
        await Assert.That(output).Contains("REQ-B-ONE: changed text");
        await Assert.That(output).Contains("REQ-B-TWO: new");
        await Assert.That(output).Contains("TEST-C-ONE: marked tests changed");
        await Assert.That(output).Contains("Outside errors:");
    }

    [Test, Property("Card", "TEST-TRACE-SCOPE-UNKNOWN")]
    public async Task UnknownOrMalformedOnlyExitsTwoSuggestsClosestAndWritesNothing()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-EXPORT-CSV"));
        workspace.WriteCards(TraceWorkspace.Card("TEST-EXPORT-CSV", "REQ-EXPORT-CSV"));
        workspace.Write("tests/All.cs", TraceWorkspace.MarkedTest("TEST-EXPORT-CSV", "ExportCsv"));
        workspace.Run("accept");

        string beforeLock = File.ReadAllText(Path.Join(workspace.Root, "spec", "trace.lock"));

        (int badIdExit, _, string badIdError) = workspace.Run(
            "accept",
            "--only",
            "REQ-EXPORT-CSV",
            "--only",
            "REQ-EXPORT-CVS");
        (int badAreaExit, _, string badAreaError) = workspace.Run("accept", "--only", "EXPROT");
        (int malformedExit, _, string malformedError) = workspace.Run("accept", "--only", "bad_token");

        string afterLock = File.ReadAllText(Path.Join(workspace.Root, "spec", "trace.lock"));

        await Assert.That(badIdExit).IsEqualTo(2);
        await Assert.That(badIdError).Contains("Did you mean REQ-EXPORT-CSV?");
        await Assert.That(badAreaExit).IsEqualTo(2);
        await Assert.That(badAreaError).Contains("Did you mean EXPORT?");
        await Assert.That(malformedExit).IsEqualTo(2);
        await Assert.That(malformedError).Contains("Malformed --only");
        await Assert.That(afterLock).IsEqualTo(beforeLock);
    }

    [Test, Property("Card", "TEST-TRACE-SCOPE-START")]
    public async Task ScopedAcceptWithoutLockExitsTwoAndCreatesNoLock()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-EXPORT-CSV"));

        (int exitCode, _, string error) = workspace.Run("accept", "--only", "EXPORT");

        await Assert.That(exitCode).IsEqualTo(2);
        await Assert.That(error).Contains("Run accept without --only first.");
        await Assert.That(File.Exists(Path.Join(workspace.Root, "spec", "trace.lock"))).IsFalse();
    }

    [Test, Property("Card", "TEST-TRACE-CLOSED-GAP")]
    public async Task ClosedGapsDisappearFromReportAndDropTheirReasonOnAccept()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-BASE-ONE"));
        workspace.WriteCards(TraceWorkspace.Card("TEST-BASE-ONE", "REQ-BASE-ONE"));
        workspace.Write("tests/Base.cs", TraceWorkspace.MarkedTest("TEST-BASE-ONE", "BaseOne"));
        workspace.Run("accept");

        // Add one requirement without card and two cards without markers; accept with product-fact reason.
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-BASE-ONE")
            + TraceWorkspace.Requirement("REQ-EXPORT-CSV")
            + TraceWorkspace.Requirement("REQ-EXPORT-PDF"));
        workspace.WriteCards(
            TraceWorkspace.Card("TEST-BASE-ONE", "REQ-BASE-ONE")
            + TraceWorkspace.Card("TEST-EXPORT-PDF", "REQ-EXPORT-PDF")
            + TraceWorkspace.Card("TEST-EXPORT-PDF-EMPTY", "REQ-EXPORT-PDF"));
        (int gapAccept, _, _) = workspace.Run(
            "accept",
            "--only",
            "EXPORT",
            "--allow-gap",
            "the export page is not built yet");

        await Assert.That(gapAccept).IsEqualTo(0);

        // Close REQ-EXPORT-CSV (add card + test) and TEST-EXPORT-PDF (add test); leave TEST-EXPORT-PDF-EMPTY open.
        workspace.WriteCards(
            TraceWorkspace.Card("TEST-BASE-ONE", "REQ-BASE-ONE")
            + TraceWorkspace.Card("TEST-EXPORT-CSV", "REQ-EXPORT-CSV")
            + TraceWorkspace.Card("TEST-EXPORT-PDF", "REQ-EXPORT-PDF")
            + TraceWorkspace.Card("TEST-EXPORT-PDF-EMPTY", "REQ-EXPORT-PDF"));
        workspace.Write(
            "tests/Base.cs",
            TraceWorkspace.MarkedTest("TEST-BASE-ONE", "BaseOne")
            + TraceWorkspace.MarkedTest("TEST-EXPORT-CSV", "ExportCsv")
            + TraceWorkspace.MarkedTest("TEST-EXPORT-PDF", "ExportPdf"));

        (_, string reportBeforeAccept, _) = workspace.Run("report");
        int start = reportBeforeAccept.IndexOf("Accepted gaps:", StringComparison.Ordinal);
        int end = reportBeforeAccept.IndexOf("Open gaps:", StringComparison.Ordinal);
        string acceptedGapsSection = reportBeforeAccept[start..end];

        await Assert.That(acceptedGapsSection).DoesNotContain("REQ-EXPORT-CSV:");
        await Assert.That(acceptedGapsSection).DoesNotContain("TEST-EXPORT-PDF:");
        await Assert.That(acceptedGapsSection).Contains("TEST-EXPORT-PDF-EMPTY: the export page is not built yet");

        (int closeAccept, _, _) = workspace.Run("accept", "--only", "EXPORT");
        string lockText = File.ReadAllText(Path.Join(workspace.Root, "spec", "trace.lock"));

        await Assert.That(closeAccept).IsEqualTo(0);
        await Assert.That(_LineFor(lockText, "REQ-EXPORT-CSV")).Contains("\tdue\t-\t");
        await Assert.That(_LineFor(lockText, "TEST-EXPORT-PDF")).Contains("\tdue\t-\t");
        await Assert.That(_LineFor(lockText, "TEST-EXPORT-PDF-EMPTY")).Contains("the export page is not built yet");
    }

    /// <summary>Extracts the single lock line starting with <paramref name="id"/>.</summary>
    /// <param name="lockText">Full contents of <c>spec/trace.lock</c>.</param>
    /// <param name="id">Entry ID prefix.</param>
    /// <returns>The matching line.</returns>
    private static string _LineFor(string lockText, string id)
    {
        foreach (string line in lockText.Split('\n'))
        {
            if (line.StartsWith(id + "\t", StringComparison.Ordinal))
            {
                return line;
            }
        }

        return string.Empty;
    }
}
