// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace ReqTrace.Tests;

/// <summary>Tests for <c>reqtrace status</c> text, <c>--open</c>, <c>--only</c>, and <c>--json</c> output.</summary>
public sealed class StatusTests
{
    [Test, Property("Card", "TEST-TRACE-STATUS")]
    public async Task StatusReportsPerAreaTotalsOpenItemsScopedFilterJsonAndRejectsUnknownScope()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-DONE-OK", "Done feature works.", met: "✅")
            + TraceWorkspace.Requirement("REQ-CHARTS-BAR", "Render bar charts.")
            + TraceWorkspace.Requirement("REQ-PROFILES-UNVERIFIED", "Load profiles.")
            + TraceWorkspace.Requirement("REQ-PROFILES-FAILED", "Save profiles.", met: "❌")
            + TraceWorkspace.Requirement("REQ-PROFILES-CHANGED", "Validate profile names.", met: "✅"));
        workspace.WriteCards(
            TraceWorkspace.Card("TEST-DONE-OK", "REQ-DONE-OK", status: "✅")
            + TraceWorkspace.Card("TEST-PROFILES-UNVERIFIED", "REQ-PROFILES-UNVERIFIED", status: "✅")
            + TraceWorkspace.Card("TEST-PROFILES-FAILED", "REQ-PROFILES-FAILED", status: "✅")
            + TraceWorkspace.Card("TEST-PROFILES-CHANGED", "REQ-PROFILES-CHANGED", status: "✅"));
        workspace.Write(
            "tests/AllTests.cs",
            TraceWorkspace.MarkedTest("TEST-DONE-OK", "DoneOk")
            + TraceWorkspace.MarkedTest("TEST-PROFILES-UNVERIFIED", "ProfilesUnverified")
            + TraceWorkspace.MarkedTest("TEST-PROFILES-FAILED", "ProfilesFailed")
            + TraceWorkspace.MarkedTest("TEST-PROFILES-CHANGED", "ProfilesChanged"));

        // Baseline: accept all as due, then set CHARTS to planned, then reword REQ-PROFILES-CHANGED (creates C3)
        // and add one unaccepted proposed requirement plus one unmarked active card in PROFILES.
        (int baselineExit, _, _) = workspace.Run("accept", "--allow-gap", "charts are not built yet");
        (int plannedExit, _, _) = workspace.Run("accept", "--only", "CHARTS", "--planned");
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-DONE-OK", "Done feature works.", met: "✅")
            + TraceWorkspace.Requirement("REQ-CHARTS-BAR", "Render bar charts.")
            + TraceWorkspace.Requirement("REQ-PROFILES-UNVERIFIED", "Load profiles.")
            + TraceWorkspace.Requirement("REQ-PROFILES-FAILED", "Save profiles.", met: "❌")
            + TraceWorkspace.Requirement("REQ-PROFILES-CHANGED", "Validate profile names strictly.", met: "✅")
            + TraceWorkspace.Requirement("REQ-PROFILES-DRAFT", "Import profiles.", state: "proposed"));
        workspace.WriteCards(
            TraceWorkspace.Card("TEST-DONE-OK", "REQ-DONE-OK", status: "✅")
            + TraceWorkspace.Card("TEST-PROFILES-UNVERIFIED", "REQ-PROFILES-UNVERIFIED", status: "✅")
            + TraceWorkspace.Card("TEST-PROFILES-FAILED", "REQ-PROFILES-FAILED", status: "✅")
            + TraceWorkspace.Card("TEST-PROFILES-CHANGED", "REQ-PROFILES-CHANGED", status: "✅")
            + TraceWorkspace.Card("TEST-PROFILES-UNMARKED", "REQ-PROFILES-UNVERIFIED", status: "⬜"));

        (int fullExit, string fullOut, _) = workspace.Run("status");
        (int openExit, string openOut, _) = workspace.Run("status", "--open");
        (int scopedExit, string scopedOut, _) = workspace.Run("status", "--only", "PROFILES");
        (int jsonExit, string jsonOut, _) = workspace.Run("status", "--open", "--json");
        (int badExit, _, string badErr) = workspace.Run("status", "--only", "UNKNOWN");

        await Assert.That(baselineExit).IsEqualTo(0);
        await Assert.That(plannedExit).IsEqualTo(0);
        await Assert.That(fullExit).IsEqualTo(0);
        await Assert.That(openExit).IsEqualTo(0);
        await Assert.That(scopedExit).IsEqualTo(0);
        await Assert.That(jsonExit).IsEqualTo(0);
        await Assert.That(badExit).IsEqualTo(2);
        await Assert.That(badErr).Contains("UNKNOWN");

        // Full text output shows all three areas and every open bucket.
        await Assert.That(fullOut).Contains("Status (all): 6 requirements (5 active · 1 proposed · 0 retired)");
        await Assert.That(fullOut).Contains("2/5 Met (2 ⬜ · 1 ❌)");
        await Assert.That(fullOut).Contains("1 planned · 4 due · 1 unaccepted");
        await Assert.That(fullOut).Contains("DONE");
        await Assert.That(fullOut).Contains("CHARTS");
        await Assert.That(fullOut).Contains("PROFILES");
        await Assert.That(fullOut).Contains(
            "Unaccepted (2): REQ-PROFILES-DRAFT (proposed), TEST-PROFILES-UNMARKED (active)");
        await Assert.That(fullOut).Contains("Planned (1): REQ-CHARTS-BAR");
        await Assert.That(fullOut).Contains("Missing card [L4] (1): REQ-CHARTS-BAR (planned)");
        await Assert.That(fullOut).Contains("Missing marker [L6] (1): TEST-PROFILES-UNMARKED (error)");
        await Assert.That(fullOut).Contains("Unverified [Met ⬜] (2): REQ-CHARTS-BAR, REQ-PROFILES-UNVERIFIED");
        await Assert.That(fullOut).Contains("Failed [Met ❌] (1): REQ-PROFILES-FAILED");
        await Assert.That(fullOut).Contains("Unconfirmed [C3] (1): TEST-PROFILES-CHANGED");

        // --open omits the complete DONE area while keeping CHARTS and PROFILES.
        await Assert.That(openOut).Contains("Areas with open items:");
        await Assert.That(openOut).DoesNotContain("  DONE ");
        await Assert.That(openOut).Contains("CHARTS");
        await Assert.That(openOut).Contains("PROFILES");

        // --only PROFILES excludes DONE and CHARTS.
        await Assert.That(scopedOut).Contains("Status (scoped):");
        await Assert.That(scopedOut).Contains("PROFILES");
        await Assert.That(scopedOut).DoesNotContain("CHARTS");
        await Assert.That(scopedOut).DoesNotContain("DONE");

        // JSON contract carries schemaVersion 1, totals, filtered areas, and open arrays.
        using JsonDocument doc = JsonDocument.Parse(jsonOut);
        JsonElement root = doc.RootElement;
        await Assert.That(root.GetProperty("schemaVersion").GetInt32()).IsEqualTo(1);
        await Assert.That(root.GetProperty("hasAcceptedState").GetBoolean()).IsTrue();
        await Assert.That(root.GetProperty("isScoped").GetBoolean()).IsFalse();
        await Assert.That(root.GetProperty("openOnly").GetBoolean()).IsTrue();
        await Assert.That(root.GetProperty("totals").GetProperty("requirements").GetInt32()).IsEqualTo(6);
        await Assert.That(root.GetProperty("totals").GetProperty("planned").GetInt32()).IsEqualTo(1);
        await Assert.That(root.GetProperty("totals").GetProperty("unaccepted").GetInt32()).IsEqualTo(1);
        await Assert.That(root.GetProperty("totals").GetProperty("failed").GetInt32()).IsEqualTo(1);
        await Assert.That(root.GetProperty("areas").GetArrayLength()).IsEqualTo(2);
        JsonElement open = root.GetProperty("open");
        await Assert.That(open.GetProperty("unaccepted")[0].GetString()).IsEqualTo("REQ-PROFILES-DRAFT");
        await Assert.That(open.GetProperty("planned")[0].GetString()).IsEqualTo("REQ-CHARTS-BAR");
        await Assert.That(open.GetProperty("missingCard")[0].GetString()).IsEqualTo("REQ-CHARTS-BAR");
        await Assert.That(open.GetProperty("missingMarker")[0].GetString()).IsEqualTo("TEST-PROFILES-UNMARKED");
        await Assert.That(open.GetProperty("failed")[0].GetString()).IsEqualTo("REQ-PROFILES-FAILED");
        await Assert.That(open.GetProperty("unconfirmed")[0].GetString()).IsEqualTo("TEST-PROFILES-CHANGED");
    }

    [Test]
    public async Task StatusWithoutLockCleanRepoAndHelpOutputBehaveCorrectly()
    {
        using TraceWorkspace workspace = new();
        workspace.WriteRequirements(
            TraceWorkspace.Requirement("REQ-CORE-RUN", "Core runs.", met: "✅")
            + "\n## Retired\n\n- **REQ-CORE-OLD** — Old behavior.\n  - **State:** retired\n");
        workspace.WriteCards(TraceWorkspace.Card("TEST-CORE-RUN", "REQ-CORE-RUN", status: "✅"));
        workspace.Write("tests/CoreTests.cs", TraceWorkspace.MarkedTest("TEST-CORE-RUN", "CoreRuns"));

        // Before accept: notes missing accepted state and lists unaccepted entries.
        (int beforeExit, string beforeOut, _) = workspace.Run("status");
        await Assert.That(beforeExit).IsEqualTo(0);
        await Assert.That(beforeOut).Contains("No accepted state yet.");
        await Assert.That(beforeOut).Contains("Unaccepted (2): REQ-CORE-RUN (active), TEST-CORE-RUN (active)");

        // After accept: zero open items, retired requirement counted but not open, --open shows no open areas.
        (int acceptExit, _, _) = workspace.Run("accept");
        (int cleanExit, string cleanOut, _) = workspace.Run("status", "--open");
        (int helpExit, string helpOut, _) = workspace.Run("--help");

        await Assert.That(acceptExit).IsEqualTo(0);
        await Assert.That(cleanExit).IsEqualTo(0);
        await Assert.That(cleanOut).Contains("2 requirements (1 active · 0 proposed · 1 retired)");
        await Assert.That(cleanOut).Contains("Open / To do:\n  none".Replace("\n", Environment.NewLine));
        await Assert.That(cleanOut).DoesNotContain("REQ-CORE-OLD");
        await Assert.That(helpExit).IsEqualTo(0);
        await Assert.That(helpOut).Contains("reqtrace status [--only <ID-or-AREA|@<file>>]... [--open] [--json]");
    }
}
