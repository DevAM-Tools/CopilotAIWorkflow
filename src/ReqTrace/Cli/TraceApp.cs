// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace ReqTrace;

/// <summary>
/// Runs one command. Separate from the process entry so that tests drive the whole tool without a process.
/// </summary>
internal static class TraceApp
{
    /// <summary>Gap reason written on pre-existing gaps of an initial baseline or upgraded v1 lock.</summary>
    private const string _StartingPointGapReason = "starting point";

    #region Entry

    /// <summary>Runs the tool.</summary>
    /// <param name="args">Command-line arguments.</param>
    /// <param name="workingDirectory">Directory the search for the repository starts from.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The process exit code.</returns>
    public static int Run(string[] args, string workingDirectory, TextWriter output, TextWriter error)
    {
        if (args.Length > 0 && args[0] is "--help" or "-h" or "help")
        {
            output.WriteLine(CliOptions.Usage);
            return CliOptions.ExitOk;
        }

        if (!CliOptions.TryParse(args, out CliOptions? options, out string parseError))
        {
            error.WriteLine(parseError);
            error.WriteLine(CliOptions.Usage);
            return CliOptions.ExitUsage;
        }

        // syntax reads no file, so it runs outside a repository too: an agent may need the form before spec/ exists.
        if (options!.Command == TraceCommand.Syntax) // TryParse returned true, so options is set.
        {
            SyntaxWriter.Write(output, options.Syntax);
            return CliOptions.ExitOk;
        }

        if (!RepositoryLocator.TryFind(workingDirectory, out string root))
        {
            error.WriteLine("No spec/index.md found here or in any parent folder.");
            return CliOptions.ExitUsage;
        }

        // Expected input failures end as exit code 2 with the reason; anything else is a bug and stays an exception.
        try
        {
            return _RunCommand(options!, workingDirectory, root, output, error);
        }
        catch (IOException exception)
        {
            error.WriteLine(Invariant($"Cannot read input: {exception.Message}"));
            return CliOptions.ExitUsage;
        }
        catch (InvalidDataException exception)
        {
            error.WriteLine(exception.Message);
            return CliOptions.ExitUsage;
        }
        catch (UnauthorizedAccessException exception)
        {
            error.WriteLine(Invariant($"Cannot read input: {exception.Message}"));
            return CliOptions.ExitUsage;
        }
    }

    /// <summary>Dispatches a parsed command.</summary>
    /// <param name="options">The options.</param>
    /// <param name="workingDirectory">Caller's working directory for relative <c>@&lt;file&gt;</c> paths.</param>
    /// <param name="root">Repository root.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The process exit code.</returns>
    private static int _RunCommand(
        CliOptions options,
        string workingDirectory,
        string root,
        TextWriter output,
        TextWriter error)
    {
        return options.Command switch
        {
            TraceCommand.Show => _Show(options.Id!, root, output, error),
            TraceCommand.Report => _Report(options, workingDirectory, root, output, error),
            TraceCommand.Status => _Status(options, workingDirectory, root, output, error),
            TraceCommand.Accept => _Accept(options, workingDirectory, root, output, error),
            TraceCommand.Due => _Due(options, workingDirectory, root, output, error),
            TraceCommand.Confirm => _Confirm(options.Id!, options.Note!, root, output, error),
            _ => _Check(options, workingDirectory, root, output, error),
        };
    }

    #endregion

    #region Commands

    /// <summary>Runs check, optionally filtered by <c>--only</c>.</summary>
    /// <param name="options">The options.</param>
    /// <param name="workingDirectory">Working directory for relative scope files.</param>
    /// <param name="root">Repository root.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The process exit code.</returns>
    private static int _Check(
        CliOptions options,
        string workingDirectory,
        string root,
        TextWriter output,
        TextWriter error)
    {
        TraceOutcome outcome = TraceChecker.Run(root, options.ResultsPath);
        TraceSnapshot snapshot = outcome.Snapshot;

        IReadOnlyList<Finding> findings = outcome.Findings;
        bool isScoped = false;
        int outsideErrors = 0;
        if (options.Only.Count > 0)
        {
            if (!ScopeFilter.TryResolve(
                options.Only,
                workingDirectory,
                snapshot,
                outcome.Accepted,
                out ScopeFilter? scope,
                out string scopeError))
            {
                error.WriteLine(scopeError);
                return CliOptions.ExitUsage;
            }

            isScoped = true;
            List<Finding> inScope = [];
            if (outcome.Accepted is not null)
            {
                inScope.AddRange(scope!.FindStaleOutsideProofs(snapshot, outcome.Accepted));
            }

            for (int index = 0; index < outcome.Findings.Count; index++)
            {
                Finding finding = outcome.Findings[index];
                if (scope!.IsInScope(finding, snapshot)) // TryResolve succeeded, so scope is non-null.
                {
                    inScope.Add(finding);
                }
                else if (finding.Severity == Severity.Error)
                {
                    outsideErrors++;
                }
            }

            findings = inScope;
        }

        CheckResult result = new(
            findings,
            snapshot.Requirements.Count,
            snapshot.Cards.Count,
            snapshot.Markers.Count,
            snapshot.IgnoredPaths.Count,
            outcome.EvidenceChecked,
            outcome.Accepted is not null,
            isScoped,
            outsideErrors);
        if (options.Json)
        {
            FindingWriter.WriteJson(output, result);
        }
        else
        {
            FindingWriter.WriteText(output, result);
        }

        return _HasError(result.Findings)
            ? CliOptions.ExitFindings
            : CliOptions.ExitOk;
    }

    /// <summary>Runs show.</summary>
    /// <param name="id">The ID.</param>
    /// <param name="root">Repository root.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The process exit code.</returns>
    private static int _Show(string id, string root, TextWriter output, TextWriter error)
    {
        TraceSnapshot snapshot = SnapshotReader.Read(root);
        if (ReportWriter.WriteShow(output, snapshot, id))
        {
            return CliOptions.ExitOk;
        }

        List<string> known = [];
        foreach (Requirement requirement in snapshot.Requirements)
        {
            known.Add(requirement.Id);
        }

        foreach (TestCard card in snapshot.Cards)
        {
            known.Add(card.Id);
        }

        string closest = LinkChecker.Closest(id, known);
        error.WriteLine(closest.Length > 0
            ? Invariant($"Unknown ID: {id}. Did you mean {closest}?")
            : Invariant($"Unknown ID: {id}."));
        return CliOptions.ExitUsage;
    }

    /// <summary>Runs report, optionally filtered by <c>--only</c>.</summary>
    /// <param name="options">The options.</param>
    /// <param name="workingDirectory">Working directory for relative scope files.</param>
    /// <param name="root">Repository root.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The process exit code.</returns>
    private static int _Report(
        CliOptions options,
        string workingDirectory,
        string root,
        TextWriter output,
        TextWriter error)
    {
        TraceOutcome outcome = TraceChecker.Run(root, null);
        ScopeFilter? scope = null;
        if (options.Only.Count > 0
            && !ScopeFilter.TryResolve(
                options.Only,
                workingDirectory,
                outcome.Snapshot,
                outcome.Accepted,
                out scope,
                out string scopeError))
        {
            error.WriteLine(scopeError);
            return CliOptions.ExitUsage;
        }

        ReportWriter.WriteReport(output, outcome, scope);
        return CliOptions.ExitOk;
    }

    /// <summary>Runs status, optionally filtered by <c>--only</c>, <c>--open</c>, and <c>--json</c>.</summary>
    /// <param name="options">The options.</param>
    /// <param name="workingDirectory">Working directory for relative scope files.</param>
    /// <param name="root">Repository root.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The process exit code.</returns>
    private static int _Status(
        CliOptions options,
        string workingDirectory,
        string root,
        TextWriter output,
        TextWriter error)
    {
        TraceOutcome outcome = TraceChecker.Run(root, null);
        ScopeFilter? scope = null;
        if (options.Only.Count > 0
            && !ScopeFilter.TryResolve(
                options.Only,
                workingDirectory,
                outcome.Snapshot,
                outcome.Accepted,
                out scope,
                out string scopeError))
        {
            error.WriteLine(scopeError);
            return CliOptions.ExitUsage;
        }

        if (options.Json)
        {
            StatusWriter.WriteJson(output, outcome, scope, options.OpenOnly);
        }
        else
        {
            StatusWriter.WriteText(output, outcome, scope, options.OpenOnly);
        }

        return CliOptions.ExitOk;
    }

    /// <summary>
    /// Runs accept: refuses while in-scope errors exist, records only scope entries when <c>--only</c> is set,
    /// sets <see cref="ProofState.Planned"/> when <c>--planned</c> is set, and drops closed-gap reasons.
    /// </summary>
    /// <param name="options">The options.</param>
    /// <param name="workingDirectory">Working directory for relative scope files.</param>
    /// <param name="root">Repository root.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The process exit code.</returns>
    private static int _Accept(
        CliOptions options,
        string workingDirectory,
        string root,
        TextWriter output,
        TextWriter error)
    {
        TraceOutcome outcome = TraceChecker.Run(root, null);
        bool isScoped = options.Only.Count > 0;
        ScopeFilter? scope = null;
        if (isScoped)
        {
            if (outcome.Accepted is null)
            {
                error.WriteLine("--only requires an accepted state. Run accept without --only first.");
                return CliOptions.ExitUsage;
            }

            if (!ScopeFilter.TryResolve(
                options.Only,
                workingDirectory,
                outcome.Snapshot,
                outcome.Accepted,
                out scope,
                out string scopeError))
            {
                error.WriteLine(scopeError);
                return CliOptions.ExitUsage;
            }
        }

        List<Finding> refused = [];
        int outsideErrors = 0;
        if (isScoped)
        {
            refused.AddRange(scope!.FindStaleOutsideProofs(outcome.Snapshot, outcome.Accepted!));
        }

        foreach (Finding finding in outcome.Findings)
        {
            if (finding.Severity != Severity.Error)
            {
                // Promoting an unclosed planned gap to due without --allow-gap must refuse instead of writing due\t-.
                bool promotingPlannedGap = !options.Planned
                    && options.AllowGapReason is null
                    && Rules.IsGap(finding.Rule)
                    && outcome.Accepted is not null
                    && (!isScoped || scope!.IsInScope(finding, outcome.Snapshot))
                    && outcome.Accepted.TryGetValue(finding.Subject, out LockEntry? plannedEntry)
                    && plannedEntry.ProofState == ProofState.Planned;
                if (promotingPlannedGap)
                {
                    refused.Add(finding with { Severity = Severity.Error });
                }

                continue;
            }

            if (isScoped && !scope!.IsInScope(finding, outcome.Snapshot))
            {
                outsideErrors++;
                continue;
            }

            if (Rules.IsGap(finding.Rule) && (options.Planned || options.AllowGapReason is not null))
            {
                continue;
            }

            refused.Add(finding);
        }

        if (refused.Count > 0)
        {
            output.WriteLine("Not accepted. Resolve these first:");
            TraceSnapshot read = outcome.Snapshot;
            CheckResult result = new(
                refused,
                read.Requirements.Count,
                read.Cards.Count,
                read.Markers.Count,
                0,
                true,
                true);
            FindingWriter.WriteText(output, result);
            return CliOptions.ExitFindings;
        }

        ProofState targetProofState = options.Planned
            ? ProofState.Planned
            : ProofState.Due;
        HashSet<string> openGaps = outcome.GapIds();
        List<LockEntry> entries = _BuildEntries(outcome, options.AllowGapReason, targetProofState, openGaps, scope,
            out int recordedCount);
        TraceLock.Write(root, entries);

        string proofWord = TraceLock.FormatProofState(targetProofState);
        output.WriteLine(Invariant($"Accepted {recordedCount} entries ({proofWord})."));
        if (outcome.Accepted is null)
        {
            output.WriteLine("This is the starting point: gaps present now stay open and do not block.");
        }
        else if (isScoped)
        {
            List<LeftOutEntry> leftOut = scope!.CollectLeftOut(outcome.Snapshot, outcome.Accepted);
            if (leftOut.Count > 0)
            {
                output.WriteLine("Left out:");
                for (int index = 0; index < leftOut.Count; index++)
                {
                    output.WriteLine(Invariant($"  {leftOut[index].Id}: {leftOut[index].Kind}"));
                }
            }

            string outsideSuffix = outsideErrors == 1
                ? string.Empty
                : "s";
            output.WriteLine(Invariant($"Outside errors: {outsideErrors} error{outsideSuffix}"));
        }

        return CliOptions.ExitOk;
    }

    /// <summary>Moves accepted <see cref="ProofState.Planned"/> entries in scope to
    /// <see cref="ProofState.Due"/>.</summary>
    /// <param name="options">The options (must contain <c>--only</c>).</param>
    /// <param name="workingDirectory">Working directory for relative scope files.</param>
    /// <param name="root">Repository root.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The process exit code.</returns>
    private static int _Due(
        CliOptions options,
        string workingDirectory,
        string root,
        TextWriter output,
        TextWriter error)
    {
        TraceOutcome outcome = TraceChecker.Run(root, null);
        if (outcome.Accepted is null)
        {
            error.WriteLine("No accepted state yet. Run accept first.");
            return CliOptions.ExitUsage;
        }

        if (!ScopeFilter.TryResolve(
            options.Only,
            workingDirectory,
            outcome.Snapshot,
            outcome.Accepted,
            out ScopeFilter? scope,
            out string scopeError))
        {
            error.WriteLine(scopeError);
            return CliOptions.ExitUsage;
        }

        List<string> unaccepted = [];
        foreach (string id in scope!.Ids)
        {
            if (!outcome.Accepted.ContainsKey(id))
            {
                unaccepted.Add(id);
            }
        }

        if (unaccepted.Count > 0)
        {
            unaccepted.Sort(StringComparer.Ordinal);
            error.WriteLine(Invariant(
                $"Cannot move unaccepted entries to due: {string.Join(", ", unaccepted)}. Run accept first."));
            return CliOptions.ExitFindings;
        }

        HashSet<string> openGaps = outcome.GapIds();
        Dictionary<string, LockEntry> updated = _UpgradeLegacyEntries(outcome.Accepted, openGaps);
        int moved = 0;
        foreach (string id in scope.Ids)
        {
            LockEntry existing = updated[id];
            if (existing.ProofState == ProofState.Planned)
            {
                updated[id] = existing with { ProofState = ProofState.Due, GapReason = string.Empty, IsLegacyV1 =
                    false };
                moved++;
            }
        }

        TraceLock.Write(root, updated.Values);
        output.WriteLine(Invariant($"Moved {moved} entries to due."));
        return CliOptions.ExitOk;
    }

    /// <summary>Runs confirm.</summary>
    /// <param name="id">The card ID.</param>
    /// <param name="note">What was checked.</param>
    /// <param name="root">Repository root.</param>
    /// <param name="output">Standard output.</param>
    /// <param name="error">Standard error.</param>
    /// <returns>The process exit code.</returns>
    private static int _Confirm(string id, string note, string root, TextWriter output, TextWriter error)
    {
        TraceOutcome outcome = TraceChecker.Run(root, null);
        TraceSnapshot snapshot = outcome.Snapshot;
        Dictionary<string, LockEntry>? accepted = outcome.Accepted;
        if (accepted is null || !accepted.TryGetValue(id, out LockEntry? entry))
        {
            error.WriteLine(Invariant($"{id} is not in the accepted state."));
            return CliOptions.ExitUsage;
        }

        TestCard? card = null;
        foreach (TestCard candidate in snapshot.Cards)
        {
            if (string.Equals(candidate.Id, id, StringComparison.Ordinal))
            {
                card = candidate;
            }
        }

        if (card is null || !ChangeChecker.TryStamp(card, ChangeChecker.RequirementsById(snapshot), out string stamp))
        {
            error.WriteLine(Invariant($"{id} is not a test card whose requirements exist."));
            return CliOptions.ExitUsage;
        }

        Dictionary<string, LockEntry> updated = _UpgradeLegacyEntries(accepted, outcome.GapIds());
        updated[id] = updated[id] with { RequirementStamp = stamp, Note = note, IsLegacyV1 = false };
        TraceLock.Write(root, updated.Values);
        output.WriteLine(Invariant($"Confirmed {id}."));
        return CliOptions.ExitOk;
    }

    #endregion

    #region Helpers

    /// <summary>
    /// Builds the next lock entry list: unscoped replaces all entries from the snapshot, whereas scoped updates only
    /// entries inside <paramref name="scope"/> and preserves every other lock line verbatim.
    /// </summary>
    /// <param name="outcome">The check outcome.</param>
    /// <param name="reason">Reason for gaps, or null.</param>
    /// <param name="proofState">Target proof state for recorded entries.</param>
    /// <param name="openGaps">Entry IDs that currently have an open L4/L6 gap.</param>
    /// <param name="scope">Optional scope filter for <c>--only</c>.</param>
    /// <param name="recordedCount">Receives how many entries were recorded by this call.</param>
    /// <returns>Entries to write to <c>spec/trace.lock</c>.</returns>
    private static List<LockEntry> _BuildEntries(
        TraceOutcome outcome,
        string? reason,
        ProofState proofState,
        HashSet<string> openGaps,
        ScopeFilter? scope,
        out int recordedCount)
    {
        TraceSnapshot snapshot = outcome.Snapshot;
        Dictionary<string, LockEntry>? accepted = outcome.Accepted;
        Dictionary<string, Requirement> requirements = ChangeChecker.RequirementsById(snapshot);
        Dictionary<string, int> markers = ChangeChecker.CountMarkers(snapshot);

        Dictionary<string, LockEntry> result = scope is not null && accepted is not null
            ? _UpgradeLegacyEntries(accepted, openGaps)
            : new(StringComparer.Ordinal);
        recordedCount = 0;

        foreach (Requirement requirement in requirements.Values)
        {
            if (scope is not null && !scope.ContainsId(requirement.Id))
            {
                continue;
            }

            string id = requirement.Id;
            string gap = _GapReason(accepted, id, openGaps, reason, proofState);
            string text = SpecText.Obligation(requirement);
            string hash = SpecText.Fingerprint(requirement);
            result[id] = new(
                id,
                hash,
                _StateWord(requirement.State),
                gap,
                0,
                string.Empty,
                string.Empty,
                text,
                proofState,
                IsLegacyV1: false);
            recordedCount++;
        }

        foreach (TestCard card in snapshot.Cards)
        {
            if (scope is not null && !scope.ContainsId(card.Id))
            {
                continue;
            }

            string stamp = ChangeChecker.TryStamp(card, requirements, out string current)
                ? current
                : string.Empty;
            string note = accepted is not null && accepted.TryGetValue(card.Id, out LockEntry? previous)
                ? previous.Note
                : string.Empty;
            string gap = _GapReason(accepted, card.Id, openGaps, reason, proofState);
            int marked = markers.GetValueOrDefault(card.Id);
            result[card.Id] = new(
                card.Id,
                SpecText.Fingerprint(card),
                _StateWord(card.State),
                gap,
                marked,
                stamp,
                note,
                string.Empty,
                proofState,
                IsLegacyV1: false);
            recordedCount++;
        }

        return [.. result.Values];
    }

    /// <summary>
    /// Clones <paramref name="accepted"/> and ensures untouched legacy v1 rows with pre-existing open gaps keep a
    /// non-empty gap reason when serialized to v2 so upgrading from 0.2.0 never turns old gaps into errors.
    /// </summary>
    /// <param name="accepted">Existing lock entries.</param>
    /// <param name="openGaps">Currently open gap IDs.</param>
    /// <returns>Mutable copy ready for selective updates.</returns>
    private static Dictionary<string, LockEntry> _UpgradeLegacyEntries(
        Dictionary<string, LockEntry> accepted,
        HashSet<string> openGaps)
    {
        Dictionary<string, LockEntry> copy = new(accepted.Count, StringComparer.Ordinal);
        foreach (KeyValuePair<string, LockEntry> pair in accepted)
        {
            LockEntry entry = pair.Value;
            if (entry.IsLegacyV1 && entry.GapReason.Length == 0 && openGaps.Contains(entry.Id))
            {
                entry = entry with { GapReason = _StartingPointGapReason, IsLegacyV1 = false };
            }

            copy[pair.Key] = entry;
        }

        return copy;
    }

    /// <summary>
    /// Returns the gap reason to store for an accepted entry: empty whenever the gap closed or the entry is planned;
    /// otherwise the supplied reason, the existing reason, or <see cref="_StartingPointGapReason"/> on initial
    /// baseline.
    /// </summary>
    /// <param name="accepted">The accepted state, or null.</param>
    /// <param name="id">The entry ID.</param>
    /// <param name="openGaps">Entry IDs with an open L4/L6 gap right now.</param>
    /// <param name="reason">Reason from <c>--allow-gap</c>, or null.</param>
    /// <param name="proofState">Target proof state.</param>
    /// <returns>The reason, or an empty string.</returns>
    private static string _GapReason(
        Dictionary<string, LockEntry>? accepted,
        string id,
        HashSet<string> openGaps,
        string? reason,
        ProofState proofState)
    {
        if (!openGaps.Contains(id) || proofState == ProofState.Planned)
        {
            return string.Empty;
        }

        if (reason is not null)
        {
            return reason;
        }

        if (accepted is null)
        {
            return _StartingPointGapReason;
        }

        if (accepted.TryGetValue(id, out LockEntry? previous))
        {
            if (previous.GapReason.Length > 0)
            {
                return previous.GapReason;
            }

            if (previous.IsLegacyV1)
            {
                return _StartingPointGapReason;
            }
        }

        return string.Empty;
    }

    /// <summary>Returns the lock word for a state.</summary>
    /// <param name="state">The state.</param>
    /// <returns>The word.</returns>
    private static string _StateWord(EntryState state)
    {
        return state switch
        {
            EntryState.Proposed => "proposed",
            EntryState.Retired => "retired",
            _ => "active",
        };
    }

    /// <summary>Returns whether any finding is an error.</summary>
    /// <param name="findings">The findings.</param>
    /// <returns>Whether the run fails.</returns>
    private static bool _HasError(IReadOnlyList<Finding> findings)
    {
        for (int index = 0; index < findings.Count; index++)
        {
            if (findings[index].Severity == Severity.Error)
            {
                return true;
            }
        }

        return false;
    }

    #endregion
}
