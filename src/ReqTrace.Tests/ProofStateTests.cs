// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace ReqTrace.Tests;

/// <summary>Proof states (planned vs due), reqtrace due, scoped check/report, and v1 lock compatibility.</summary>
public sealed class ProofStateTests
{
    [Test, Property("Card", "TEST-TRACE-PROOF-STATES")]
    public async Task PlannedEntriesStayOpenGapsWhileDueEntriesFailAndLegacyV1LocksUpgradeCleanly()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-CHARTS-BAR", "Render bar charts.")
            + TraceWorkspace.Requirement("REQ-PROFILES-LOAD", "Load profiles."));
        workspace.WriteCards(TraceWorkspace.Card("TEST-PROFILES-LOAD", "REQ-PROFILES-LOAD"));

        // Approve both as planned, then start building profiles (move profiles to due).
        (int initExit, _, _) = workspace.Run("accept", "--planned");
        (int dueExit, _, _) = workspace.Run("due", "--only", "PROFILES");

        (int checkExit, string checkOut, _) = workspace.Run("check");

        await Assert.That(initExit).IsEqualTo(0);
        await Assert.That(dueExit).IsEqualTo(0);
        await Assert.That(checkExit).IsEqualTo(1);
        await Assert.That(checkOut).Contains("TEST-PROFILES-LOAD has no marked test.");
        await Assert.That(checkOut).DoesNotContain("REQ-CHARTS-BAR has no active test card.");
        await Assert.That(checkOut).Contains("1 error · 1 open gap");

        // Verify legacy v1 8-column lock file reads seamlessly and preserves pre-existing open gaps on upgrade.
        using TraceWorkspace legacy = new();
        legacy.WriteRequirements(
            TraceWorkspace.Requirement("REQ-OLD-GAP", "Existing unproven feature.")
            + TraceWorkspace.Requirement("REQ-NEW-FEAT", "New feature."));
        legacy.WriteCards(TraceWorkspace.Card("TEST-NEW-FEAT", "REQ-NEW-FEAT"));
        legacy.Write("tests/New.cs", TraceWorkspace.MarkedTest("TEST-NEW-FEAT", "NewFeat"));
        string oldHash = SpecText.Fingerprint("Existing unproven feature. | A person sees it.");
        legacy.Write(
            "spec/trace.lock",
            "# reqtrace lock v1\n"
            + Invariant($"REQ-OLD-GAP\t{oldHash}\tactive\t-\t0\t-\t-\tExisting unproven feature. | A person sees it.\n"));

        // Reading v1 directly: REQ-OLD-GAP stays open gap, only unaccepted REQ-NEW-FEAT is accepted cleanly.
        (int legacyAccept, _, _) = legacy.Run("accept", "--only", "NEW");
        (int legacyCheck, string legacyOut, _) = legacy.Run("check");

        await Assert.That(legacyAccept).IsEqualTo(0);
        await Assert.That(legacyCheck).IsEqualTo(0);
        await Assert.That(legacyOut).Contains("0 errors · 1 open gap");
    }

    [Test, Property("Card", "TEST-TRACE-MARK-DUE")]
    public async Task DueMovesOnlyScopedPlannedEntriesAndRefusesInvalidCalls()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-CHARTS-BAR")
            + TraceWorkspace.Requirement("REQ-PROFILES-LOAD"));

        // Before any lock exists: due exits 2.
        (int noLockExit, _, _) = workspace.Run("due", "--only", "PROFILES");
        (int noOnlyExit, _, _) = workspace.Run("due");

        await Assert.That(noLockExit).IsEqualTo(2);
        await Assert.That(noOnlyExit).IsEqualTo(2);

        workspace.Run("accept", "--planned");
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-CHARTS-BAR")
            + TraceWorkspace.Requirement("REQ-PROFILES-LOAD")
            + TraceWorkspace.Requirement("REQ-UNACCEPTED-DRAFT"));

        // Unaccepted entry in scope refuses with exit 1 without writing.
        (int unacceptedExit, _, string unacceptedErr) = workspace.Run("due", "--only", "REQ-UNACCEPTED-DRAFT");
        await Assert.That(unacceptedExit).IsEqualTo(1);
        await Assert.That(unacceptedErr).Contains("REQ-UNACCEPTED-DRAFT");

        string beforeLock = File.ReadAllText(Path.Join(workspace.Root, "spec", "trace.lock"));
        string chartsBefore = _LineFor(beforeLock, "REQ-CHARTS-BAR");

        (int dueExit, string dueOut, _) = workspace.Run("due", "--only", "PROFILES");
        (int secondDueExit, string secondDueOut, _) = workspace.Run("due", "--only", "PROFILES");

        string afterLock = File.ReadAllText(Path.Join(workspace.Root, "spec", "trace.lock"));
        string chartsAfter = _LineFor(afterLock, "REQ-CHARTS-BAR");

        await Assert.That(dueExit).IsEqualTo(0);
        await Assert.That(dueOut).Contains("Moved 1 entries to due.");
        await Assert.That(secondDueExit).IsEqualTo(0);
        await Assert.That(secondDueOut).Contains("Moved 0 entries to due.");
        await Assert.That(chartsAfter).IsEqualTo(chartsBefore);
        await Assert.That(_LineFor(afterLock, "REQ-PROFILES-LOAD")).Contains("\tdue\t");
    }

    [Test, Property("Card", "TEST-TRACE-SCOPED-CHECK")]
    public async Task ScopedCheckFailsOnlyOnScopeErrorsAndReportsOutsideErrorCount()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-CHARTS-BAR")
            + TraceWorkspace.Requirement("REQ-PROFILES-LOAD"));
        workspace.Run("accept", "--planned");
        workspace.Run("due", "--only", "PROFILES");

        (int chartsExit, string chartsOut, _) = workspace.Run("check", "--only", "CHARTS");
        (int profilesExit, string profilesOut, _) = workspace.Run("check", "--only", "PROFILES");

        await Assert.That(chartsExit).IsEqualTo(0);
        await Assert.That(chartsOut).Contains("Outside scope: 1 error");
        await Assert.That(chartsOut).Contains("Result: 0 errors · 1 open gap");
        await Assert.That(profilesExit).IsEqualTo(1);
        await Assert.That(profilesOut).Contains("REQ-PROFILES-LOAD has no active test card.");
        await Assert.That(profilesOut).Contains("Outside scope: 0 errors");
    }

    [Test, Property("Card", "TEST-TRACE-SCOPED-REPORT")]
    public async Task ScopedReportPrintsSummaryCountsAndFiltersUnrelatedAreas()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-CHARTS-BAR", "Render charts.")
            + TraceWorkspace.Requirement("REQ-PROFILES-LOAD", "Load profiles.", met: "✅")
            + TraceWorkspace.Requirement("REQ-PROFILES-SAVE", "Save profiles."));
        workspace.WriteCards(
            TraceWorkspace.Card("TEST-PROFILES-LOAD", "REQ-PROFILES-LOAD")
            + TraceWorkspace.Card("TEST-PROFILES-SAVE", "REQ-PROFILES-SAVE"));
        workspace.Write("tests/Profiles.cs", TraceWorkspace.MarkedTest("TEST-PROFILES-LOAD", "LoadProfiles"));
        workspace.Run("accept", "--planned");
        workspace.Run("due", "--only", "REQ-PROFILES-LOAD", "--only", "TEST-PROFILES-LOAD");

        // Reword REQ-PROFILES-LOAD and add a new draft REQ-PROFILES-EDIT.
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-CHARTS-BAR", "Render charts.")
            + TraceWorkspace.Requirement("REQ-PROFILES-LOAD", "Load profiles fast.", met: "✅")
            + TraceWorkspace.Requirement("REQ-PROFILES-SAVE", "Save profiles.")
            + TraceWorkspace.Requirement("REQ-PROFILES-EDIT", "Edit profiles."));

        (int exitCode, string report, _) = workspace.Run("report", "--only", "PROFILES");

        await Assert.That(exitCode).IsEqualTo(0);
        await Assert.That(report).Contains(
            "Scope: 4 accepted (2 planned · 2 due) · 1 new · 1 changed · 1 unconfirmed · 1/3 Met · 2 errors · 1 open gap");
        await Assert.That(report).Contains("Errors:");
        await Assert.That(report).Contains("REQ-PROFILES-LOAD: removed");
        await Assert.That(report).Contains("TEST-PROFILES-SAVE has no marked test. (planned)");
        await Assert.That(report).DoesNotContain("REQ-CHARTS-BAR");
    }

    [Test]
    public async Task PromotingUnclosedPlannedGapWithoutAllowGapRefusesAndLeavesLockUnchanged()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-CHARTS-BAR")
            + TraceWorkspace.Requirement("REQ-PROFILES-LOAD"));
        workspace.Run("accept", "--planned");

        string beforeLock = File.ReadAllText(Path.Join(workspace.Root, "spec", "trace.lock"));
        (int refusedExit, string refusedOut, _) = workspace.Run("accept", "--only", "CHARTS");
        string afterLock = File.ReadAllText(Path.Join(workspace.Root, "spec", "trace.lock"));

        await Assert.That(refusedExit).IsEqualTo(1);
        await Assert.That(refusedOut).Contains("Not accepted.");
        await Assert.That(refusedOut).Contains("REQ-CHARTS-BAR has no active test card.");
        await Assert.That(afterLock).IsEqualTo(beforeLock);
    }

    [Test]
    public async Task OutsideTypoMarkerCloserToOutsideCardStaysOutOfScope()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-A-ONE")
            + TraceWorkspace.Requirement("REQ-B-ONE"));
        workspace.WriteCards(
            TraceWorkspace.Card("TEST-A-ONE", "REQ-A-ONE")
            + TraceWorkspace.Card("TEST-B-ONE", "REQ-B-ONE"));
        workspace.Write(
            "tests/All.cs",
            TraceWorkspace.MarkedTest("TEST-A-ONE", "TestA")
            + TraceWorkspace.MarkedTest("TEST-B-ONE", "TestB"));
        workspace.Run("accept", "--planned");

        // Add outside typo TEST-B-ONF (distance 1 from TEST-B-ONE, distance 2 from TEST-A-ONE); must stay outside A.
        workspace.Write(
            "tests/All.cs",
            TraceWorkspace.MarkedTest("TEST-A-ONE", "TestA")
            + TraceWorkspace.MarkedTest("TEST-B-ONE", "TestB")
            + TraceWorkspace.MarkedTest("TEST-B-ONF", "OutsideTypo"));

        (int checkExit, string checkOut, _) = workspace.Run("check", "--only", "A");
        (int acceptExit, _, _) = workspace.Run("accept", "--only", "A");

        await Assert.That(checkExit).IsEqualTo(0);
        await Assert.That(checkOut).Contains("Outside scope: 1 error");
        await Assert.That(acceptExit).IsEqualTo(0);
    }

    [Test]
    public async Task ScopedCheckCatchesRuleC4TypoMarkersAndReportsScopedJsonFields()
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

        // Reword B outside scope, add card in A proving B -> check --only A must report C4.
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-A-ONE", "A original.")
            + TraceWorkspace.Requirement("REQ-B-ONE", "B reworded outside."));
        workspace.WriteCards(
            TraceWorkspace.Card("TEST-A-ONE", "REQ-A-ONE")
            + TraceWorkspace.Card("TEST-A-TWO", "REQ-B-ONE")
            + TraceWorkspace.Card("TEST-B-ONE", "REQ-B-ONE"));
        workspace.Write(
            "tests/All.cs",
            TraceWorkspace.MarkedTest("TEST-A-ONE", "TestA")
            + TraceWorkspace.MarkedTest("TEST-A-TWO", "TestA2")
            + TraceWorkspace.MarkedTest("TEST-A-ONF", "TypoMarker")
            + TraceWorkspace.MarkedTest("TEST-B-ONE", "TestB"));

        (int checkExit, string checkJson, _) = workspace.Run("check", "--only", "A", "--json");
        using JsonDocument doc = JsonDocument.Parse(checkJson);

        await Assert.That(checkExit).IsEqualTo(1);
        await Assert.That(doc.RootElement.GetProperty("isScoped").GetBoolean()).IsTrue();
        await Assert.That(doc.RootElement.GetProperty("outsideErrors").GetInt32()).IsGreaterThanOrEqualTo(1);
        await Assert.That(checkJson).Contains("\"C4\"");
        await Assert.That(checkJson).Contains("\"L3\"");
    }

    [Test]
    public async Task RewordedCardlessPlannedRequirementFailsCheckUntilReaccepted()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-CHARTS-BAR", "Render bar charts."));
        workspace.Run("accept", "--planned");

        (int beforeEdit, _, _) = workspace.Run("check");
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-CHARTS-BAR", "Render pie charts instead."));
        (int afterEdit, string afterOut, _) = workspace.Run("check");

        await Assert.That(beforeEdit).IsEqualTo(0);
        await Assert.That(afterEdit).IsEqualTo(1);
        await Assert.That(afterOut).Contains("REQ-CHARTS-BAR has no active test card.");
    }

    [Test]
    public async Task PlannedMetRequirementWithMissingTrxEvidenceReportsOpenGapNotError()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-CHARTS-BAR", met: "✅"));
        workspace.WriteCards(TraceWorkspace.Card("TEST-CHARTS-BAR", "REQ-CHARTS-BAR"));
        workspace.Write("tests/Charts.cs", TraceWorkspace.MarkedTest("TEST-CHARTS-BAR", "RenderBar"));
        workspace.Write("artifacts/empty.trx", "<TestRun><Results></Results></TestRun>");
        workspace.Run("accept", "--planned");

        (int plannedExit, string plannedOut, _) = workspace.Run("check", "--results", "artifacts/empty.trx");
        workspace.Run("due", "--only", "CHARTS");
        (int dueExit, string dueOut, _) = workspace.Run("check", "--results", "artifacts/empty.trx");

        await Assert.That(plannedExit).IsEqualTo(0);
        await Assert.That(plannedOut).Contains("0 errors · 1 open gap");
        await Assert.That(dueExit).IsEqualTo(1);
        await Assert.That(dueOut).Contains("E1");
    }

    [Test]
    public async Task MalformedV2ProofStateInLockExitsTwo()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(TraceWorkspace.Requirement("REQ-AREA-ONE"));
        workspace.Write(
            "spec/trace.lock",
            "# reqtrace lock v2\nREQ-AREA-ONE\tabcdef123456\tactive\tmaybe\t-\t0\t-\t-\tText\n");

        (int exitCode, _, string error) = workspace.Run("check");

        await Assert.That(exitCode).IsEqualTo(2);
        await Assert.That(error).Contains("Malformed line in spec/trace.lock");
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
