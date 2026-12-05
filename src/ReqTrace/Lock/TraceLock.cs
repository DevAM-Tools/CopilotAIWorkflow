// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace ReqTrace;

/// <summary>Whether an accepted entry's missing proof is expected (<see cref="Planned"/>) or an error
/// (<see cref="Due"/>).</summary>
internal enum ProofState
{
    /// <summary>Active or built entry where missing cards, markers, or test evidence fail check.</summary>
    Due,

    /// <summary>Approved requirement/card text not yet started; missing cards, markers, or evidence are expected
    /// gaps.</summary>
    Planned,
}

/// <summary>What was accepted for one entry.</summary>
/// <param name="Id">The entry ID.</param>
/// <param name="Hash">Fingerprint of its text.</param>
/// <param name="State">Life-cycle state word.</param>
/// <param name="GapReason">Why a gap was accepted; empty when none was.</param>
/// <param name="Marked">Number of marked tests; cards only.</param>
/// <param name="RequirementStamp">Fingerprints of the proved requirements when last confirmed; cards only.</param>
/// <param name="Note">What a person or reviewer checked; empty when never confirmed.</param>
/// <param name="Text">The accepted text, which lets the report show removed and added words; requirements only.</param>
/// <param name="ProofState">Whether missing proof is expected (<see cref="ProofState.Planned"/>) or due.</param>
/// <param name="IsLegacyV1">Whether this row was read from an 8-column v1 lock file.</param>
internal sealed record LockEntry(
    string Id,
    string Hash,
    string State,
    string GapReason,
    int Marked,
    string RequirementStamp,
    string Note,
    string Text,
    ProofState ProofState = ProofState.Due,
    bool IsLegacyV1 = false);

/// <summary>
/// Reads and writes <c>spec/trace.lock</c>, the accepted state, as sorted text that reviews well in git.
/// Reads both v1 (8 columns, defaulting to <see cref="ProofState.Due"/>) and v2 (9 columns) seamlessly.
/// </summary>
/// <remarks>Sync: docs/agents.md § Accepted state.</remarks>
internal static class TraceLock
{
    /// <summary>The first line of a v2 lock file.</summary>
    private const string _Header = "# reqtrace lock v2";

    /// <summary>The field that stands for an empty value.</summary>
    private const string _Empty = "-";

    /// <summary>Number of tab-separated columns in a v1 lock file.</summary>
    private const int _V1Columns = 8;

    /// <summary>Number of tab-separated columns in a v2 lock file.</summary>
    private const int _V2Columns = 9;

    /// <summary>Reads the accepted state.</summary>
    /// <param name="root">Repository root.</param>
    /// <returns>Entries by ID, or null when nothing was accepted yet.</returns>
    /// <exception cref="InvalidDataException">The file is malformed.</exception>
    /// <exception cref="IOException">The file cannot be read.</exception>
    public static Dictionary<string, LockEntry>? Read(string root)
    {
        string path = _Path(root);
        if (!File.Exists(path))
        {
            return null;
        }

        Dictionary<string, LockEntry> entries = new(StringComparer.Ordinal);
        using StreamReader reader = new(path, Encoding.UTF8);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }

            entries[line.Split('\t')[0]] = _ParseLine(line);
        }

        return entries;
    }

    /// <summary>Writes the accepted state atomically in v2 format, so a crash leaves the previous file
    /// intact.</summary>
    /// <param name="root">Repository root.</param>
    /// <param name="entries">The entries.</param>
    /// <exception cref="IOException">The file cannot be written.</exception>
    public static void Write(string root, IEnumerable<LockEntry> entries)
    {
        List<LockEntry> sorted = [.. entries];
        sorted.Sort(static (left, right) => string.CompareOrdinal(left.Id, right.Id));

        string path = _Path(root);
        string temporary = path + ".tmp";
        using (StreamWriter writer = new(temporary, false, new UTF8Encoding(false)))
        {
            writer.NewLine = "\n";
            writer.WriteLine(_Header);
            for (int index = 0; index < sorted.Count; index++)
            {
                LockEntry entry = sorted[index];
                string proofState = FormatProofState(entry.ProofState);
                string gap = _ToField(entry.GapReason);
                string stamp = _ToField(entry.RequirementStamp);
                string note = _ToField(entry.Note);
                string text = _ToField(entry.Text);
                writer.WriteLine(Invariant(
                    $"{entry.Id}\t{entry.Hash}\t{entry.State}\t{proofState}\t{gap}\t"
                    + $"{entry.Marked}\t{stamp}\t{note}\t{text}"));
            }
        }

        File.Move(temporary, path, overwrite: true);
    }

    /// <summary>Formats a <see cref="ProofState"/> as its lock-file word.</summary>
    /// <param name="state">The proof state.</param>
    /// <returns><c>planned</c> or <c>due</c>.</returns>
    public static string FormatProofState(ProofState state)
    {
        return state == ProofState.Planned
            ? "planned"
            : "due";
    }

    /// <summary>Parses a single lock line in either v1 (8 columns) or v2 (9 columns) format.</summary>
    /// <param name="line">The non-comment line.</param>
    /// <returns>The parsed lock entry.</returns>
    /// <exception cref="InvalidDataException">The column count, proof state, or marker count is invalid.</exception>
    private static LockEntry _ParseLine(string line)
    {
        string[] parts = line.Split('\t');
        if (parts.Length == _V1Columns
            && int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int v1Marked))
        {
            return new(
                parts[0],
                parts[1],
                parts[2],
                _FromField(parts[3]),
                v1Marked,
                _FromField(parts[5]),
                _FromField(parts[6]),
                _FromField(parts[7]),
                ProofState.Due,
                IsLegacyV1: true);
        }

        if (parts.Length == _V2Columns
            && _TryParseProofState(parts[3], out ProofState proofState)
            && int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int v2Marked))
        {
            return new(
                parts[0],
                parts[1],
                parts[2],
                _FromField(parts[4]),
                v2Marked,
                _FromField(parts[6]),
                _FromField(parts[7]),
                _FromField(parts[8]),
                proofState,
                IsLegacyV1: false);
        }

        throw new InvalidDataException(Invariant($"Malformed line in spec/trace.lock: {line}"));
    }

    /// <summary>Parses the proof-state column of a v2 lock line.</summary>
    /// <param name="word">The column word.</param>
    /// <param name="state">Receives the parsed proof state.</param>
    /// <returns><see langword="true"/> when <c>planned</c> or <c>due</c>.</returns>
    private static bool _TryParseProofState(string word, out ProofState state)
    {
        if (string.Equals(word, "planned", StringComparison.Ordinal))
        {
            state = ProofState.Planned;
            return true;
        }

        if (string.Equals(word, "due", StringComparison.Ordinal))
        {
            state = ProofState.Due;
            return true;
        }

        state = ProofState.Due;
        return false;
    }

    /// <summary>Returns the path of the lock file.</summary>
    /// <param name="root">Repository root.</param>
    /// <returns>The path.</returns>
    private static string _Path(string root)
    {
        return Path.Join(root, "spec", "trace.lock");
    }

    /// <summary>Encodes a value as one column; collapsing also removes any tab that would break the format.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The field.</returns>
    private static string _ToField(string value)
    {
        string collapsed = SpecText.Collapse(value);
        return collapsed.Length == 0
            ? _Empty
            : collapsed;
    }

    /// <summary>Decodes a column.</summary>
    /// <param name="field">The field.</param>
    /// <returns>The value.</returns>
    private static string _FromField(string field)
    {
        return string.Equals(field, _Empty, StringComparison.Ordinal)
            ? string.Empty
            : field;
    }
}
