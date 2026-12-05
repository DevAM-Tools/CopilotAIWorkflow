// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace ReqTrace;

/// <summary>Counts for one requirement area or the whole evaluated scope.</summary>
/// <param name="Area">Area token, or empty string for the overall totals row.</param>
/// <param name="Requirements">Total requirements.</param>
/// <param name="Active">Active requirements.</param>
/// <param name="Proposed">Proposed requirements.</param>
/// <param name="Retired">Retired requirements.</param>
/// <param name="Planned">Non-retired requirements in <c>planned</c> proof state.</param>
/// <param name="Due">Non-retired requirements in <c>due</c> proof state.</param>
/// <param name="Unaccepted">Non-retired requirements missing from <c>spec/trace.lock</c>.</param>
/// <param name="Met">Active requirements ticked <c>Met ✅</c>.</param>
/// <param name="Unverified">Active requirements ticked <c>Met ⬜</c>.</param>
/// <param name="Failed">Active requirements ticked <c>Met ❌</c>.</param>
/// <param name="TestCards">Total test cards.</param>
/// <param name="ActiveCards">Active test cards.</param>
/// <param name="DoneCards">Active test cards ticked <c>Status ✅</c>.</param>
/// <param name="MarkedCards">Active test cards with at least one test marker.</param>
/// <param name="Errors">Error findings mapped to this area or scope.</param>
/// <param name="OpenGaps">Open/expected gap findings mapped to this area or scope.</param>
internal sealed record AreaCounts(
    string Area,
    int Requirements,
    int Active,
    int Proposed,
    int Retired,
    int Planned,
    int Due,
    int Unaccepted,
    int Met,
    int Unverified,
    int Failed,
    int TestCards,
    int ActiveCards,
    int DoneCards,
    int MarkedCards,
    int Errors,
    int OpenGaps)
{
    /// <summary>Returns whether this area still has open, unverified, failed, planned, or failing work.</summary>
    public bool HasOpenWork =>
        Proposed > 0
        || Planned > 0
        || Unaccepted > 0
        || Unverified > 0
        || Failed > 0
        || Errors > 0
        || OpenGaps > 0;
}

/// <summary>Actionable open/to-do entry lists grouped by why each item is still open.</summary>
/// <param name="Unaccepted">Non-retired entries missing from <c>spec/trace.lock</c> (formatted with state).</param>
/// <param name="UnacceptedIds">Raw entry IDs missing from <c>spec/trace.lock</c>.</param>
/// <param name="Planned">Non-retired entries accepted as <c>planned</c> and waiting for build.</param>
/// <param name="MissingCard">Active requirements with an <c>L4</c> missing-card finding (formatted).</param>
/// <param name="MissingCardIds">Raw IDs with an <c>L4</c> missing-card finding.</param>
/// <param name="MissingMarker">Active test cards with an <c>L6</c> missing-marker finding (formatted).</param>
/// <param name="MissingMarkerIds">Raw IDs with an <c>L6</c> missing-marker finding.</param>
/// <param name="Unverified">Active requirements still ticked <c>Met ⬜</c>.</param>
/// <param name="Failed">Active requirements ticked <c>Met ❌</c>.</param>
/// <param name="Unconfirmed">Test cards with a <c>C3</c> unconfirmed-change finding.</param>
internal sealed record OpenItems(
    IReadOnlyList<string> Unaccepted,
    IReadOnlyList<string> UnacceptedIds,
    IReadOnlyList<string> Planned,
    IReadOnlyList<string> MissingCard,
    IReadOnlyList<string> MissingCardIds,
    IReadOnlyList<string> MissingMarker,
    IReadOnlyList<string> MissingMarkerIds,
    IReadOnlyList<string> Unverified,
    IReadOnlyList<string> Failed,
    IReadOnlyList<string> Unconfirmed)
{
    /// <summary>Returns whether every open bucket is empty.</summary>
    public bool IsEmpty =>
        UnacceptedIds.Count == 0
        && Planned.Count == 0
        && MissingCardIds.Count == 0
        && MissingMarkerIds.Count == 0
        && Unverified.Count == 0
        && Failed.Count == 0
        && Unconfirmed.Count == 0;
}

/// <summary>Complete inventory and open-work view computed for <c>reqtrace status</c>.</summary>
/// <param name="HasAcceptedState">Whether <c>spec/trace.lock</c> exists.</param>
/// <param name="IsScoped">Whether <c>--only</c> was supplied.</param>
/// <param name="OpenOnly">Whether <c>--open</c> filters area rows to open areas.</param>
/// <param name="Totals">Aggregated counts across the evaluated scope.</param>
/// <param name="Areas">Per-area counts sorted by area token.</param>
/// <param name="Open">Grouped open/to-do IDs.</param>
internal sealed record StatusSummary(
    bool HasAcceptedState,
    bool IsScoped,
    bool OpenOnly,
    AreaCounts Totals,
    IReadOnlyList<AreaCounts> Areas,
    OpenItems Open);

/// <summary>Builds and prints requirement status summaries for humans and agents.</summary>
/// <remarks>Sync: docs/agents.md § Commands, § JSON output; .github/skills/tech-reqtrace.md.</remarks>
internal static class StatusWriter
{
    /// <summary>The version of the JSON contract.</summary>
    private const int _SchemaVersion = 1;

    /// <summary>Mutable accumulator used while aggregating one area's counts.</summary>
    private sealed class _AreaAccumulator
    {
        /// <summary>Total requirements.</summary>
        public int Requirements;

        /// <summary>Active requirements.</summary>
        public int Active;

        /// <summary>Proposed requirements.</summary>
        public int Proposed;

        /// <summary>Retired requirements.</summary>
        public int Retired;

        /// <summary>Planned non-retired requirements.</summary>
        public int Planned;

        /// <summary>Due non-retired requirements.</summary>
        public int Due;

        /// <summary>Unaccepted non-retired requirements.</summary>
        public int Unaccepted;

        /// <summary>Active Met ✅ requirements.</summary>
        public int Met;

        /// <summary>Active Met ⬜ requirements.</summary>
        public int Unverified;

        /// <summary>Active Met ❌ requirements.</summary>
        public int Failed;

        /// <summary>Total test cards.</summary>
        public int TestCards;

        /// <summary>Active test cards.</summary>
        public int ActiveCards;

        /// <summary>Active test cards with Status ✅.</summary>
        public int DoneCards;

        /// <summary>Active test cards with at least one marker.</summary>
        public int MarkedCards;

        /// <summary>Error findings in this area.</summary>
        public int Errors;

        /// <summary>Open gap findings in this area.</summary>
        public int OpenGaps;

        /// <summary>Freezes this accumulator into an immutable <see cref="AreaCounts"/> record.</summary>
        /// <param name="area">Area token or empty string for totals.</param>
        /// <returns>The immutable counts.</returns>
        public AreaCounts ToCounts(string area)
        {
            return new(
                area,
                Requirements,
                Active,
                Proposed,
                Retired,
                Planned,
                Due,
                Unaccepted,
                Met,
                Unverified,
                Failed,
                TestCards,
                ActiveCards,
                DoneCards,
                MarkedCards,
                Errors,
                OpenGaps);
        }
    }

    #region Entry

    /// <summary>Computes and writes the human-readable status summary.</summary>
    /// <param name="output">Receives the text.</param>
    /// <param name="outcome">The trace check outcome.</param>
    /// <param name="scope">Optional <c>--only</c> scope filter.</param>
    /// <param name="openOnly">Whether to restrict area rows to areas with open work.</param>
    public static void WriteText(TextWriter output, TraceOutcome outcome, ScopeFilter? scope, bool openOnly)
    {
        StatusSummary summary = Build(outcome, scope, openOnly);
        _WriteText(output, summary);
    }

    /// <summary>Computes and writes the stable JSON status payload.</summary>
    /// <param name="output">Receives the JSON line.</param>
    /// <param name="outcome">The trace check outcome.</param>
    /// <param name="scope">Optional <c>--only</c> scope filter.</param>
    /// <param name="openOnly">Whether to restrict area rows to areas with open work.</param>
    public static void WriteJson(TextWriter output, TraceOutcome outcome, ScopeFilter? scope, bool openOnly)
    {
        StatusSummary summary = Build(outcome, scope, openOnly);
        _WriteJson(output, summary);
    }

    #endregion

    #region Build

    /// <summary>Computes overall totals, per-area counts, and open to-do lists.</summary>
    /// <param name="outcome">The trace check outcome.</param>
    /// <param name="scope">Optional <c>--only</c> scope filter.</param>
    /// <param name="openOnly">Whether to restrict area rows to areas with open work.</param>
    /// <returns>The computed summary.</returns>
    public static StatusSummary Build(TraceOutcome outcome, ScopeFilter? scope, bool openOnly)
    {
        TraceSnapshot snapshot = outcome.Snapshot;
        IReadOnlyDictionary<string, LockEntry> accepted = outcome.Accepted ?? new Dictionary<string, LockEntry>();
        Dictionary<string, int> markerCounts = ChangeChecker.CountMarkers(snapshot);
        Dictionary<string, _AreaAccumulator> byArea = new(StringComparer.Ordinal);
        _AreaAccumulator totals = new();

        List<string> unacceptedText = [];
        List<string> unacceptedIds = [];
        List<string> plannedIds = [];
        List<string> unverifiedIds = [];
        List<string> failedIds = [];

        foreach (Requirement requirement in snapshot.Requirements)
        {
            if (scope is not null && !scope.ContainsId(requirement.Id))
            {
                continue;
            }

            _AreaAccumulator area = _GetArea(byArea, requirement.Id);
            _CountRequirement(
                requirement,
                accepted,
                area,
                totals,
                unacceptedText,
                unacceptedIds,
                plannedIds,
                unverifiedIds,
                failedIds);
        }

        foreach (TestCard card in snapshot.Cards)
        {
            if (scope is not null && !scope.ContainsId(card.Id))
            {
                continue;
            }

            _AreaAccumulator area = _GetArea(byArea, card.Id);
            bool hasMarker = markerCounts.GetValueOrDefault(card.Id) > 0;
            _CountCard(card, accepted, hasMarker, area, totals, unacceptedText, unacceptedIds, plannedIds);
        }

        List<Finding> findings = _CollectFindings(outcome, scope);
        Dictionary<string, string> missingCardMap = new(StringComparer.Ordinal);
        Dictionary<string, string> missingMarkerMap = new(StringComparer.Ordinal);
        HashSet<string> unconfirmedSet = new(StringComparer.Ordinal);

        foreach (Finding finding in findings)
        {
            _AreaAccumulator? area = finding.Subject.Length > 0
                ? _TryGetArea(byArea, finding.Subject)
                : null;
            if (finding.Severity == Severity.Error)
            {
                totals.Errors++;
                if (area is not null)
                {
                    area.Errors++;
                }
            }
            else if (finding.Severity == Severity.OpenGap)
            {
                totals.OpenGaps++;
                if (area is not null)
                {
                    area.OpenGaps++;
                }
            }

            if (finding.Subject.Length == 0)
            {
                continue;
            }

            if (string.Equals(finding.Rule, Rules.NoCard, StringComparison.Ordinal))
            {
                missingCardMap[finding.Subject] = _FormatGapTag(finding, accepted);
            }
            else if (string.Equals(finding.Rule, Rules.NoMarker, StringComparison.Ordinal))
            {
                missingMarkerMap[finding.Subject] = _FormatGapTag(finding, accepted);
            }
            else if (string.Equals(finding.Rule, Rules.Unconfirmed, StringComparison.Ordinal))
            {
                unconfirmedSet.Add(finding.Subject);
            }
        }

        List<string> areaNames = [.. byArea.Keys];
        areaNames.Sort(StringComparer.Ordinal);
        List<AreaCounts> areas = [];
        for (int index = 0; index < areaNames.Count; index++)
        {
            AreaCounts counts = byArea[areaNames[index]].ToCounts(areaNames[index]);
            if (!openOnly || counts.HasOpenWork)
            {
                areas.Add(counts);
            }
        }

        unacceptedText.Sort(StringComparer.Ordinal);
        unacceptedIds.Sort(StringComparer.Ordinal);
        plannedIds.Sort(StringComparer.Ordinal);
        unverifiedIds.Sort(StringComparer.Ordinal);
        failedIds.Sort(StringComparer.Ordinal);
        List<string> missingCardIds = _SortedKeys(missingCardMap);
        List<string> missingCardText = _SortedTagged(missingCardMap, missingCardIds);
        List<string> missingMarkerIds = _SortedKeys(missingMarkerMap);
        List<string> missingMarkerText = _SortedTagged(missingMarkerMap, missingMarkerIds);
        List<string> unconfirmed = _Sorted(unconfirmedSet);

        OpenItems open = new(
            unacceptedText,
            unacceptedIds,
            plannedIds,
            missingCardText,
            missingCardIds,
            missingMarkerText,
            missingMarkerIds,
            unverifiedIds,
            failedIds,
            unconfirmed);
        return new(outcome.Accepted is not null, scope is not null, openOnly, totals.ToCounts(string.Empty), areas,
            open);
    }

    #endregion

    #region Text output

    /// <summary>Writes the human-readable status summary.</summary>
    /// <param name="output">Receives the text.</param>
    /// <param name="summary">The computed summary.</param>
    private static void _WriteText(TextWriter output, StatusSummary summary)
    {
        AreaCounts totals = summary.Totals;
        string scopeLabel = summary.IsScoped
            ? "scoped"
            : "all";
        output.WriteLine(Invariant(
            $"Status ({scopeLabel}): {totals.Requirements} requirements ({totals.Active} active · "
            + $"{totals.Proposed} proposed · {totals.Retired} retired) · {totals.Met}/{totals.Active} Met "
            + $"({totals.Unverified} ⬜ · {totals.Failed} ❌)"));
        string errorWord = totals.Errors == 1
            ? "error"
            : "errors";
        string gapWord = totals.OpenGaps == 1
            ? "open gap"
            : "open gaps";
        string cardWord = totals.TestCards == 1
            ? "test card"
            : "test cards";
        output.WriteLine(Invariant(
            $"Proof: {totals.Planned} planned · {totals.Due} due · {totals.Unaccepted} unaccepted · "
            + $"{totals.TestCards} {cardWord} ({totals.MarkedCards} marked) · "
            + $"{totals.Errors} {errorWord} · {totals.OpenGaps} {gapWord}"));

        if (!summary.HasAcceptedState)
        {
            output.WriteLine("No accepted state yet. Run accept to record the starting point.");
        }

        string areasHeading = summary.OpenOnly
            ? "Areas with open items:"
            : "Areas:";
        output.WriteLine(areasHeading);
        if (summary.Areas.Count == 0)
        {
            output.WriteLine("  none");
        }
        else
        {
            int maxWidth = 0;
            for (int index = 0; index < summary.Areas.Count; index++)
            {
                if (summary.Areas[index].Area.Length > maxWidth)
                {
                    maxWidth = summary.Areas[index].Area.Length;
                }
            }

            for (int index = 0; index < summary.Areas.Count; index++)
            {
                AreaCounts area = summary.Areas[index];
                string padded = area.Area.PadRight(maxWidth);
                string areaErrors = area.Errors == 1
                    ? "error"
                    : "errors";
                string areaGaps = area.OpenGaps == 1
                    ? "open gap"
                    : "open gaps";
                output.WriteLine(Invariant(
                    $"  {padded}  {area.Active} active · {area.Met}/{area.Active} Met · "
                    + $"{area.Planned} planned · {area.Due} due · {area.Unaccepted} unaccepted · "
                    + $"{area.Errors} {areaErrors} · {area.OpenGaps} {areaGaps}"));
            }
        }

        output.WriteLine("Open / To do:");
        if (summary.Open.IsEmpty)
        {
            output.WriteLine("  none");
            return;
        }

        _WriteBucket(output, "Unaccepted", summary.Open.Unaccepted);
        _WriteBucket(output, "Planned", summary.Open.Planned);
        _WriteBucket(output, "Missing card [L4]", summary.Open.MissingCard);
        _WriteBucket(output, "Missing marker [L6]", summary.Open.MissingMarker);
        _WriteBucket(output, "Unverified [Met ⬜]", summary.Open.Unverified);
        _WriteBucket(output, "Failed [Met ❌]", summary.Open.Failed);
        _WriteBucket(output, "Unconfirmed [C3]", summary.Open.Unconfirmed);
    }

    /// <summary>Writes one non-empty open-work bucket line.</summary>
    /// <param name="output">Receives the text.</param>
    /// <param name="label">Bucket label.</param>
    /// <param name="items">Items in the bucket.</param>
    private static void _WriteBucket(TextWriter output, string label, IReadOnlyList<string> items)
    {
        if (items.Count == 0)
        {
            return;
        }

        output.WriteLine(Invariant($"  {label} ({items.Count}): {string.Join(", ", items)}"));
    }

    #endregion

    #region JSON output

    /// <summary>Writes the stable JSON status payload.</summary>
    /// <param name="output">Receives the JSON line.</param>
    /// <param name="summary">The computed summary.</param>
    private static void _WriteJson(TextWriter output, StatusSummary summary)
    {
        ArrayBufferWriter<byte> buffer = new(4096);
        using (Utf8JsonWriter json = new(buffer))
        {
            json.WriteStartObject();
            json.WriteNumber("schemaVersion", _SchemaVersion);
            json.WriteBoolean("hasAcceptedState", summary.HasAcceptedState);
            json.WriteBoolean("isScoped", summary.IsScoped);
            json.WriteBoolean("openOnly", summary.OpenOnly);

            json.WritePropertyName("totals");
            _WriteAreaCountsJson(json, summary.Totals, includeArea: false);

            json.WriteStartArray("areas");
            for (int index = 0; index < summary.Areas.Count; index++)
            {
                _WriteAreaCountsJson(json, summary.Areas[index], includeArea: true);
            }

            json.WriteEndArray();

            json.WriteStartObject("open");
            _WriteStringArray(json, "unaccepted", summary.Open.UnacceptedIds);
            _WriteStringArray(json, "planned", summary.Open.Planned);
            _WriteStringArray(json, "missingCard", summary.Open.MissingCardIds);
            _WriteStringArray(json, "missingMarker", summary.Open.MissingMarkerIds);
            _WriteStringArray(json, "unverified", summary.Open.Unverified);
            _WriteStringArray(json, "failed", summary.Open.Failed);
            _WriteStringArray(json, "unconfirmed", summary.Open.Unconfirmed);
            json.WriteEndObject();

            json.WriteEndObject();
        }

        output.WriteLine(Encoding.UTF8.GetString(buffer.WrittenSpan));
    }

    /// <summary>Writes one <see cref="AreaCounts"/> object to JSON.</summary>
    /// <param name="json">JSON writer.</param>
    /// <param name="counts">The counts.</param>
    /// <param name="includeArea">Whether to include the <c>area</c> property.</param>
    private static void _WriteAreaCountsJson(Utf8JsonWriter json, AreaCounts counts, bool includeArea)
    {
        json.WriteStartObject();
        if (includeArea)
        {
            json.WriteString("area", counts.Area);
        }

        json.WriteNumber("requirements", counts.Requirements);
        json.WriteNumber("active", counts.Active);
        json.WriteNumber("proposed", counts.Proposed);
        json.WriteNumber("retired", counts.Retired);
        json.WriteNumber("planned", counts.Planned);
        json.WriteNumber("due", counts.Due);
        json.WriteNumber("unaccepted", counts.Unaccepted);
        json.WriteNumber("met", counts.Met);
        json.WriteNumber("unverified", counts.Unverified);
        json.WriteNumber("failed", counts.Failed);
        json.WriteNumber("testCards", counts.TestCards);
        json.WriteNumber("activeCards", counts.ActiveCards);
        json.WriteNumber("doneCards", counts.DoneCards);
        json.WriteNumber("markedCards", counts.MarkedCards);
        json.WriteNumber("errors", counts.Errors);
        json.WriteNumber("openGaps", counts.OpenGaps);
        json.WriteEndObject();
    }

    /// <summary>Writes a named JSON string array.</summary>
    /// <param name="json">JSON writer.</param>
    /// <param name="name">Property name.</param>
    /// <param name="values">Array elements.</param>
    private static void _WriteStringArray(Utf8JsonWriter json, string name, IReadOnlyList<string> values)
    {
        json.WriteStartArray(name);
        for (int index = 0; index < values.Count; index++)
        {
            json.WriteStringValue(values[index]);
        }

        json.WriteEndArray();
    }

    #endregion

    #region Helpers

    /// <summary>Updates counts and open buckets for one requirement.</summary>
    /// <param name="requirement">The requirement.</param>
    /// <param name="accepted">Accepted lock entries.</param>
    /// <param name="area">Area accumulator.</param>
    /// <param name="totals">Totals accumulator.</param>
    /// <param name="unacceptedText">Formatted unaccepted list.</param>
    /// <param name="unacceptedIds">Raw unaccepted ID list.</param>
    /// <param name="plannedIds">Planned ID list.</param>
    /// <param name="unverifiedIds">Unverified active ID list.</param>
    /// <param name="failedIds">Failed active ID list.</param>
    private static void _CountRequirement(
        Requirement requirement,
        IReadOnlyDictionary<string, LockEntry> accepted,
        _AreaAccumulator area,
        _AreaAccumulator totals,
        List<string> unacceptedText,
        List<string> unacceptedIds,
        List<string> plannedIds,
        List<string> unverifiedIds,
        List<string> failedIds)
    {
        area.Requirements++;
        totals.Requirements++;
        if (requirement.State == EntryState.Retired)
        {
            area.Retired++;
            totals.Retired++;
            return;
        }

        if (requirement.State == EntryState.Proposed)
        {
            area.Proposed++;
            totals.Proposed++;
        }
        else
        {
            area.Active++;
            totals.Active++;
            if (requirement.IsMet)
            {
                area.Met++;
                totals.Met++;
            }
            else if (requirement.IsFailed)
            {
                area.Failed++;
                totals.Failed++;
                failedIds.Add(requirement.Id);
            }
            else
            {
                area.Unverified++;
                totals.Unverified++;
                unverifiedIds.Add(requirement.Id);
            }
        }

        if (accepted.TryGetValue(requirement.Id, out LockEntry? entry))
        {
            if (entry.ProofState == ProofState.Planned)
            {
                area.Planned++;
                totals.Planned++;
                plannedIds.Add(requirement.Id);
            }
            else
            {
                area.Due++;
                totals.Due++;
            }
        }
        else
        {
            area.Unaccepted++;
            totals.Unaccepted++;
            string stateWord = requirement.State == EntryState.Proposed
                ? SpecForm.StateProposed
                : SpecForm.StateActive;
            unacceptedText.Add(Invariant($"{requirement.Id} ({stateWord})"));
            unacceptedIds.Add(requirement.Id);
        }
    }

    /// <summary>Updates counts and open buckets for one test card.</summary>
    /// <param name="card">The test card.</param>
    /// <param name="accepted">Accepted lock entries.</param>
    /// <param name="hasMarker">Whether at least one test marker references this card.</param>
    /// <param name="area">Area accumulator.</param>
    /// <param name="totals">Totals accumulator.</param>
    /// <param name="unacceptedText">Formatted unaccepted list.</param>
    /// <param name="unacceptedIds">Raw unaccepted ID list.</param>
    /// <param name="plannedIds">Planned ID list.</param>
    private static void _CountCard(
        TestCard card,
        IReadOnlyDictionary<string, LockEntry> accepted,
        bool hasMarker,
        _AreaAccumulator area,
        _AreaAccumulator totals,
        List<string> unacceptedText,
        List<string> unacceptedIds,
        List<string> plannedIds)
    {
        area.TestCards++;
        totals.TestCards++;
        if (card.State == EntryState.Retired)
        {
            return;
        }

        if (card.State == EntryState.Active)
        {
            area.ActiveCards++;
            totals.ActiveCards++;
            if (card.IsDone)
            {
                area.DoneCards++;
                totals.DoneCards++;
            }

            if (hasMarker)
            {
                area.MarkedCards++;
                totals.MarkedCards++;
            }
        }

        if (accepted.TryGetValue(card.Id, out LockEntry? entry))
        {
            if (entry.ProofState == ProofState.Planned)
            {
                plannedIds.Add(card.Id);
            }
        }
        else
        {
            string stateWord = card.State == EntryState.Proposed
                ? SpecForm.StateProposed
                : SpecForm.StateActive;
            unacceptedText.Add(Invariant($"{card.Id} ({stateWord})"));
            unacceptedIds.Add(card.Id);
        }
    }

    /// <summary>Formats an L4/L6 entry with its severity or planned tag for human output.</summary>
    /// <param name="finding">The gap finding.</param>
    /// <param name="accepted">Accepted lock entries.</param>
    /// <returns>Formatted entry string.</returns>
    private static string _FormatGapTag(Finding finding, IReadOnlyDictionary<string, LockEntry> accepted)
    {
        if (finding.Severity == Severity.Error)
        {
            return Invariant($"{finding.Subject} (error)");
        }

        if (accepted.TryGetValue(finding.Subject, out LockEntry? entry) && entry.ProofState == ProofState.Planned)
        {
            return Invariant($"{finding.Subject} (planned)");
        }

        return Invariant($"{finding.Subject} (gap)");
    }

    /// <summary>Collects in-scope findings (including scoped C4 checks when scoped).</summary>
    /// <param name="outcome">The check outcome.</param>
    /// <param name="scope">Optional scope filter.</param>
    /// <returns>Relevant findings.</returns>
    private static List<Finding> _CollectFindings(TraceOutcome outcome, ScopeFilter? scope)
    {
        if (scope is null)
        {
            return outcome.Findings;
        }

        List<Finding> filtered = [];
        if (outcome.Accepted is not null)
        {
            filtered.AddRange(scope.FindStaleOutsideProofs(outcome.Snapshot, outcome.Accepted));
        }

        for (int index = 0; index < outcome.Findings.Count; index++)
        {
            Finding finding = outcome.Findings[index];
            if (scope.IsInScope(finding, outcome.Snapshot))
            {
                filtered.Add(finding);
            }
        }

        return filtered;
    }

    /// <summary>Gets or creates the accumulator for the area token of <paramref name="id"/>.</summary>
    /// <param name="byArea">Area map.</param>
    /// <param name="id">Entry ID.</param>
    /// <returns>The area accumulator.</returns>
    private static _AreaAccumulator _GetArea(Dictionary<string, _AreaAccumulator> byArea, string id)
    {
        string areaName = _AreaName(id);
        if (!byArea.TryGetValue(areaName, out _AreaAccumulator? accumulator))
        {
            accumulator = new();
            byArea[areaName] = accumulator;
        }

        return accumulator;
    }

    /// <summary>Looks up an existing accumulator for the area token of <paramref name="id"/>.</summary>
    /// <param name="byArea">Area map.</param>
    /// <param name="id">Entry ID.</param>
    /// <returns>The accumulator if present, otherwise null.</returns>
    private static _AreaAccumulator? _TryGetArea(Dictionary<string, _AreaAccumulator> byArea, string id)
    {
        string areaName = _AreaName(id);
        return byArea.TryGetValue(areaName, out _AreaAccumulator? accumulator)
            ? accumulator
            : null;
    }

    /// <summary>Extracts the area token of an entry ID, falling back to <c>OTHER</c> when malformed.</summary>
    /// <param name="id">Entry ID.</param>
    /// <returns>Non-empty area name.</returns>
    private static string _AreaName(string id)
    {
        string area = SpecId.AreaOf(id);
        return area.Length > 0
            ? area
            : "OTHER";
    }

    /// <summary>Returns the sorted list of strings from a set.</summary>
    /// <param name="set">The source set.</param>
    /// <returns>Ordinal-sorted list.</returns>
    private static List<string> _Sorted(HashSet<string> set)
    {
        List<string> list = [.. set];
        list.Sort(StringComparer.Ordinal);
        return list;
    }

    /// <summary>Returns the sorted keys of a dictionary.</summary>
    /// <param name="map">The map.</param>
    /// <returns>Ordinal-sorted keys.</returns>
    private static List<string> _SortedKeys(Dictionary<string, string> map)
    {
        List<string> keys = [.. map.Keys];
        keys.Sort(StringComparer.Ordinal);
        return keys;
    }

    /// <summary>Returns values of <paramref name="map"/> ordered by <paramref name="sortedKeys"/>.</summary>
    /// <param name="map">The map.</param>
    /// <param name="sortedKeys">Pre-sorted keys.</param>
    /// <returns>Ordered values.</returns>
    private static List<string> _SortedTagged(Dictionary<string, string> map, List<string> sortedKeys)
    {
        List<string> values = new(sortedKeys.Count);
        for (int index = 0; index < sortedKeys.Count; index++)
        {
            values.Add(map[sortedKeys[index]]);
        }

        return values;
    }

    #endregion
}
