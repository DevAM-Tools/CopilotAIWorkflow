// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace ReqTrace;

/// <summary>An out-of-scope entry that changed since the accepted state, shown after a scoped accept.</summary>
/// <param name="Id">The entry ID.</param>
/// <param name="Kind">Short description of the change (for example, <c>new</c> or <c>changed text</c>).</param>
internal readonly record struct LeftOutEntry(string Id, string Kind);

/// <summary>
/// Resolves repeatable <c>--only</c> selectors (entry IDs, area tokens, or <c>@&lt;file&gt;</c> lists)
/// and classifies findings, stale outside proofs (<c>C4</c>), and left-out entries against the scope.
/// </summary>
/// <remarks>Sync: docs/agents.md § Commands; .github/skills/tech-reqtrace.md § Accept.</remarks>
internal sealed class ScopeFilter
{
    #region Configuration and state

    /// <summary>Resolved requirement and test-card IDs in scope.</summary>
    private readonly HashSet<string> _Ids;

    /// <summary>Repository-relative spec files holding at least one entry in scope.</summary>
    private readonly HashSet<string> _ScopeFiles;

    /// <summary>Initializes a resolved scope.</summary>
    /// <param name="ids">Resolved entry IDs in scope.</param>
    /// <param name="scopeFiles">Spec files holding at least one scope entry.</param>
    private ScopeFilter(HashSet<string> ids, HashSet<string> scopeFiles)
    {
        _Ids = ids;
        _ScopeFiles = scopeFiles;
    }

    /// <summary>Gets the resolved entry IDs in scope.</summary>
    public IReadOnlyCollection<string> Ids => _Ids;

    /// <summary>Returns whether <paramref name="id"/> belongs to this scope.</summary>
    /// <param name="id">The entry ID.</param>
    /// <returns><see langword="true"/> when in scope.</returns>
    public bool ContainsId(string id)
    {
        return _Ids.Contains(id);
    }

    #endregion

    #region Resolution

    /// <summary>Resolves <c>--only</c> selector values against the current snapshot and accepted state.</summary>
    /// <param name="rawSpecs">Selector strings from <c>--only</c>.</param>
    /// <param name="workingDirectory">Working directory for relative <c>@&lt;file&gt;</c> paths.</param>
    /// <param name="snapshot">Current repository snapshot.</param>
    /// <param name="accepted">Accepted lock entries, or null when no lock exists yet.</param>
    /// <param name="filter">Receives the resolved filter on success.</param>
    /// <param name="error">Receives an actionable error message on failure (exit 2).</param>
    /// <returns><see langword="true"/> when every selector resolved cleanly.</returns>
    public static bool TryResolve(
        IReadOnlyList<string> rawSpecs,
        string workingDirectory,
        TraceSnapshot snapshot,
        Dictionary<string, LockEntry>? accepted,
        out ScopeFilter? filter,
        out string error)
    {
        filter = null;
        error = string.Empty;

        List<string> tokens = [];
        for (int index = 0; index < rawSpecs.Count; index++)
        {
            if (!_ExpandSelector(rawSpecs[index], workingDirectory, tokens, out error))
            {
                return false;
            }
        }

        if (tokens.Count == 0)
        {
            error = "--only needs at least one ID or area.";
            return false;
        }

        HashSet<string> knownIds = new(StringComparer.Ordinal);
        HashSet<string> knownAreas = new(StringComparer.Ordinal);
        _CollectKnown(snapshot, accepted, knownIds, knownAreas);

        HashSet<string> resolved = new(StringComparer.Ordinal);
        for (int index = 0; index < tokens.Count; index++)
        {
            string token = tokens[index];
            if (!_ResolveToken(token, knownIds, knownAreas, resolved, out error))
            {
                return false;
            }
        }

        HashSet<string> files = new(StringComparer.Ordinal);
        foreach (Requirement requirement in snapshot.Requirements)
        {
            if (resolved.Contains(requirement.Id))
            {
                files.Add(requirement.File);
            }
        }

        foreach (TestCard card in snapshot.Cards)
        {
            if (resolved.Contains(card.Id))
            {
                files.Add(card.File);
            }
        }

        filter = new(resolved, files);
        return true;
    }

    /// <summary>Expands a single selector, streaming lines from <c>@&lt;file&gt;</c> when prefixed with
    /// <c>@</c>.</summary>
    /// <param name="selector">Raw selector value.</param>
    /// <param name="workingDirectory">Working directory for relative file paths.</param>
    /// <param name="tokens">Receives expanded selector tokens.</param>
    /// <param name="error">Receives the error on failure.</param>
    /// <returns><see langword="true"/> on success.</returns>
    private static bool _ExpandSelector(
        string selector,
        string workingDirectory,
        List<string> tokens,
        out string error)
    {
        error = string.Empty;
        string trimmed = selector.Trim();
        if (trimmed.Length == 0)
        {
            error = "--only needs a value.";
            return false;
        }

        if (trimmed[0] != '@')
        {
            tokens.Add(trimmed);
            return true;
        }

        string filePath = trimmed[1..].Trim();
        if (filePath.Length == 0)
        {
            error = "--only @<file> needs a file path.";
            return false;
        }

        string fullPath = Path.GetFullPath(filePath, workingDirectory);
        if (Directory.Exists(fullPath) || !File.Exists(fullPath))
        {
            error = Invariant($"Scope file not found: {filePath}.");
            return false;
        }

        int added = 0;
        using StreamReader reader = new(fullPath, Encoding.UTF8);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            string item = line.Trim();
            if (item.Length == 0 || item[0] == '#')
            {
                continue;
            }

            if (item[0] == '@')
            {
                error = Invariant($"Nested @file reference is not allowed in {filePath}: {item}.");
                return false;
            }

            tokens.Add(item);
            added++;
        }

        if (added == 0)
        {
            error = Invariant($"Scope file has no IDs or areas: {filePath}.");
            return false;
        }

        return true;
    }

    /// <summary>Collects every known requirement/card ID and area token from snapshot and accepted lock.</summary>
    /// <param name="snapshot">Current snapshot.</param>
    /// <param name="accepted">Accepted lock entries, or null.</param>
    /// <param name="knownIds">Receives all known IDs.</param>
    /// <param name="knownAreas">Receives all known area tokens.</param>
    private static void _CollectKnown(
        TraceSnapshot snapshot,
        Dictionary<string, LockEntry>? accepted,
        HashSet<string> knownIds,
        HashSet<string> knownAreas)
    {
        foreach (Requirement requirement in snapshot.Requirements)
        {
            _AddKnown(requirement.Id, knownIds, knownAreas);
        }

        foreach (TestCard card in snapshot.Cards)
        {
            _AddKnown(card.Id, knownIds, knownAreas);
        }

        if (accepted is not null)
        {
            foreach (string id in accepted.Keys)
            {
                _AddKnown(id, knownIds, knownAreas);
            }
        }
    }

    /// <summary>Adds an ID and its area token to the lookup sets.</summary>
    /// <param name="id">Entry ID.</param>
    /// <param name="knownIds">Known ID set.</param>
    /// <param name="knownAreas">Known area set.</param>
    private static void _AddKnown(string id, HashSet<string> knownIds, HashSet<string> knownAreas)
    {
        knownIds.Add(id);
        string area = SpecId.AreaOf(id);
        if (area.Length > 0)
        {
            knownAreas.Add(area);
        }
    }

    /// <summary>Resolves one ID or area token into <paramref name="resolved"/>.</summary>
    /// <param name="token">The selector token.</param>
    /// <param name="knownIds">All known entry IDs.</param>
    /// <param name="knownAreas">All known area tokens.</param>
    /// <param name="resolved">Receives matching IDs.</param>
    /// <param name="error">Receives error text on mismatch.</param>
    /// <returns><see langword="true"/> when matched.</returns>
    private static bool _ResolveToken(
        string token,
        HashSet<string> knownIds,
        HashSet<string> knownAreas,
        HashSet<string> resolved,
        out string error)
    {
        error = string.Empty;
        if (token.StartsWith("REQ-", StringComparison.Ordinal) || token.StartsWith("TEST-", StringComparison.Ordinal))
        {
            ReadOnlySpan<char> prefix = token.StartsWith("REQ-", StringComparison.Ordinal)
                ? "REQ"
                : "TEST";
            if (!SpecId.IsValid(token, prefix))
            {
                string suggestion = LinkChecker.Closest(token, knownIds);
                error = suggestion.Length > 0
                    ? Invariant($"Malformed --only ID: {token}. Did you mean {suggestion}?")
                    : Invariant($"Malformed --only ID: {token}.");
                return false;
            }

            if (!knownIds.Contains(token))
            {
                string suggestion = LinkChecker.Closest(token, knownIds);
                error = suggestion.Length > 0
                    ? Invariant($"Unknown --only ID: {token}. Did you mean {suggestion}?")
                    : Invariant($"Unknown --only ID: {token}.");
                return false;
            }

            resolved.Add(token);
            return true;
        }

        if (!SpecId.IsAreaToken(token))
        {
            string suggestion = LinkChecker.Closest(token, knownIds);
            if (suggestion.Length == 0)
            {
                suggestion = LinkChecker.Closest(token, knownAreas);
            }

            error = suggestion.Length > 0
                ? Invariant($"Malformed --only value: {token}. Did you mean {suggestion}?")
                : Invariant($"Malformed --only value: {token}. Use an ID (REQ-…/TEST-…) or area token.");
            return false;
        }

        if (!knownAreas.Contains(token))
        {
            string suggestion = LinkChecker.Closest(token, knownAreas);
            error = suggestion.Length > 0
                ? Invariant($"Unknown --only area: {token}. Did you mean {suggestion}?")
                : Invariant($"Unknown --only area: {token}.");
            return false;
        }

        foreach (string id in knownIds)
        {
            if (string.Equals(SpecId.AreaOf(id), token, StringComparison.Ordinal))
            {
                resolved.Add(id);
            }
        }

        return true;
    }

    #endregion

    #region Scope queries

    /// <summary>
    /// Returns whether <paramref name="finding"/> falls within this scope for scoped <c>check</c> and <c>accept</c>.
    /// </summary>
    /// <param name="finding">The finding to classify.</param>
    /// <param name="snapshot">Current repository snapshot.</param>
    /// <returns><see langword="true"/> when the finding belongs to this scope.</returns>
    public bool IsInScope(Finding finding, TraceSnapshot snapshot)
    {
        if (string.Equals(finding.Rule, Rules.BadIgnore, StringComparison.Ordinal))
        {
            return true;
        }

        if (finding.Rule.Length > 0 && finding.Rule[0] == 'F')
        {
            return _ScopeFiles.Contains(finding.File);
        }

        if (string.Equals(finding.Rule, Rules.Unconfirmed, StringComparison.Ordinal))
        {
            return _Ids.Contains(finding.Subject) || _CardProvesScopeRequirement(finding.Subject, snapshot);
        }

        if (string.Equals(finding.Rule, Rules.Stale, StringComparison.Ordinal)
            || string.Equals(finding.Rule, Rules.Ambiguous, StringComparison.Ordinal))
        {
            return _MethodBelongsToScope(finding.Subject, snapshot);
        }

        if (string.Equals(finding.Rule, Rules.UnknownCard, StringComparison.Ordinal))
        {
            if (_Ids.Contains(finding.Subject))
            {
                return true;
            }

            List<string> allCards = new(snapshot.Cards.Count);
            for (int index = 0; index < snapshot.Cards.Count; index++)
            {
                allCards.Add(snapshot.Cards[index].Id);
            }

            string closest = LinkChecker.Closest(finding.Subject, allCards);
            return closest.Length > 0 && _Ids.Contains(closest);
        }

        return _Ids.Contains(finding.Subject);
    }

    /// <summary>
    /// Finds <see cref="Rules.StaleOutsideProof"/> (<c>C4</c>) violations: active cards in scope that prove an
    /// out-of-scope requirement whose text is new or changed since <paramref name="accepted"/>.
    /// </summary>
    /// <param name="snapshot">Current snapshot.</param>
    /// <param name="accepted">Accepted lock entries.</param>
    /// <returns>All <c>C4</c> findings.</returns>
    public List<Finding> FindStaleOutsideProofs(TraceSnapshot snapshot, Dictionary<string, LockEntry> accepted)
    {
        Dictionary<string, Requirement> requirements = ChangeChecker.RequirementsById(snapshot);
        List<Finding> findings = [];
        foreach (TestCard card in snapshot.Cards)
        {
            if (card.State == EntryState.Retired || !_Ids.Contains(card.Id))
            {
                continue;
            }

            for (int index = 0; index < card.Proves.Count; index++)
            {
                string reqId = card.Proves[index];
                if (_Ids.Contains(reqId) || !requirements.TryGetValue(reqId, out Requirement? requirement))
                {
                    continue;
                }

                string hash = SpecText.Fingerprint(requirement);
                bool unapproved = !accepted.TryGetValue(reqId, out LockEntry? entry)
                    || !string.Equals(entry.Hash, hash, StringComparison.Ordinal);
                if (unapproved)
                {
                    findings.Add(Rules.Create(
                        Rules.StaleOutsideProof,
                        Severity.Error,
                        card.File,
                        card.Line,
                        card.Id,
                        reqId));
                }
            }
        }

        return findings;
    }

    /// <summary>
    /// Lists every out-of-scope entry that differs from <paramref name="accepted"/> so a forgotten ID is visible.
    /// </summary>
    /// <param name="snapshot">Current snapshot.</param>
    /// <param name="accepted">Accepted lock entries before this scoped accept.</param>
    /// <returns>Sorted list of left-out entries and their change kind.</returns>
    public List<LeftOutEntry> CollectLeftOut(TraceSnapshot snapshot, Dictionary<string, LockEntry> accepted)
    {
        List<LeftOutEntry> leftOut = [];
        Dictionary<string, Requirement> requirements = ChangeChecker.RequirementsById(snapshot);
        Dictionary<string, TestCard> cards = new(StringComparer.Ordinal);
        foreach (TestCard card in snapshot.Cards)
        {
            cards.TryAdd(card.Id, card);
        }

        Dictionary<string, int> markers = ChangeChecker.CountMarkers(snapshot);

        foreach (Requirement requirement in requirements.Values)
        {
            if (_Ids.Contains(requirement.Id))
            {
                continue;
            }

            if (!accepted.TryGetValue(requirement.Id, out LockEntry? previous))
            {
                leftOut.Add(new(requirement.Id, "new"));
            }
            else if (requirement.State == EntryState.Retired
                && !string.Equals(previous.State, "retired", StringComparison.Ordinal))
            {
                leftOut.Add(new(requirement.Id, "retired"));
            }
            else if (!string.Equals(previous.Hash, SpecText.Fingerprint(requirement), StringComparison.Ordinal))
            {
                leftOut.Add(new(requirement.Id, "changed text"));
            }
            else if (!string.Equals(previous.State, _StateWord(requirement.State), StringComparison.Ordinal))
            {
                leftOut.Add(new(requirement.Id, "changed state"));
            }
        }

        foreach (TestCard card in cards.Values)
        {
            if (_Ids.Contains(card.Id))
            {
                continue;
            }

            if (!accepted.TryGetValue(card.Id, out LockEntry? previous))
            {
                leftOut.Add(new(card.Id, "new"));
            }
            else if (card.State == EntryState.Retired
                && !string.Equals(previous.State, "retired", StringComparison.Ordinal))
            {
                leftOut.Add(new(card.Id, "retired"));
            }
            else if (!string.Equals(previous.Hash, SpecText.Fingerprint(card), StringComparison.Ordinal))
            {
                leftOut.Add(new(card.Id, "changed text"));
            }
            else if (markers.GetValueOrDefault(card.Id) != previous.Marked)
            {
                leftOut.Add(new(card.Id, "marked tests changed"));
            }
            else if (!string.Equals(previous.State, _StateWord(card.State), StringComparison.Ordinal))
            {
                leftOut.Add(new(card.Id, "changed state"));
            }
        }

        foreach (string id in accepted.Keys)
        {
            if (!_Ids.Contains(id) && !requirements.ContainsKey(id) && !cards.ContainsKey(id))
            {
                leftOut.Add(new(id, "vanished"));
            }
        }

        leftOut.Sort(static (left, right) => string.CompareOrdinal(left.Id, right.Id));
        return leftOut;
    }

    /// <summary>Returns whether a card proves at least one requirement in scope.</summary>
    /// <param name="cardId">The card ID.</param>
    /// <param name="snapshot">Current snapshot.</param>
    /// <returns><see langword="true"/> when any proved requirement is in scope.</returns>
    private bool _CardProvesScopeRequirement(string cardId, TraceSnapshot snapshot)
    {
        foreach (TestCard card in snapshot.Cards)
        {
            if (!string.Equals(card.Id, cardId, StringComparison.Ordinal))
            {
                continue;
            }

            for (int index = 0; index < card.Proves.Count; index++)
            {
                if (_Ids.Contains(card.Proves[index]))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Returns whether a test method marks a card in scope or proving a requirement in scope.</summary>
    /// <param name="method">Test method name.</param>
    /// <param name="snapshot">Current snapshot.</param>
    /// <returns><see langword="true"/> when linked to scope.</returns>
    private bool _MethodBelongsToScope(string method, TraceSnapshot snapshot)
    {
        foreach (Marker marker in snapshot.Markers)
        {
            if (string.Equals(marker.Method, method, StringComparison.Ordinal)
                && (_Ids.Contains(marker.CardId) || _CardProvesScopeRequirement(marker.CardId, snapshot)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Maps an entry state to its lock word.</summary>
    /// <param name="state">The state.</param>
    /// <returns>The lowercase word.</returns>
    private static string _StateWord(EntryState state)
    {
        return state switch
        {
            EntryState.Proposed => "proposed",
            EntryState.Retired => "retired",
            _ => "active",
        };
    }

    #endregion
}
