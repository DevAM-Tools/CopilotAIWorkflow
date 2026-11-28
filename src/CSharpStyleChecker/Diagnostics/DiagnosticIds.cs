// Copyright © 2026 DevAM. Licensed under the MIT License. See LICENSE in the repository root.

namespace CSharpStyleChecker.Diagnostics;

/// <summary>Diagnostic identifier constants. No mutable state; safe to read from concurrent analyzer actions.</summary>
internal static class DiagnosticIds
{
    #region Fields

    /// <summary>Line exceeds maximum length.</summary>
    public const string LineLength = CSharpStyleChecker.Helpers.LineLengthConfig.DiagnosticId;

    /// <summary>Implicit or explicit <c>var</c> usage.</summary>
    public const string NoVar = "CSC002";

    /// <summary>Private member naming violation.</summary>
    public const string PrivateNaming = "CSC003";

    /// <summary>Blocking task usage.</summary>
    public const string TaskBlocking = "CSC004";

    /// <summary>Using directive outside global usings file.</summary>
    public const string GlobalUsingsOnly = "CSC005";

    /// <summary>Multiple exit points on the same source line.</summary>
    public const string MultipleExitsPerLine = "CSC006";

    /// <summary>Non-atomic access to a volatile field.</summary>
    public const string VolatileFieldAccess = "CSC007";

    /// <summary>Redundant explicit type in object or collection creation.</summary>
    public const string TargetTypedCreation = "CSC008";

    /// <summary>Culture-sensitive formatting without invariant culture.</summary>
    public const string InvariantCultureFormatting = "CSC009";

    #endregion
}
