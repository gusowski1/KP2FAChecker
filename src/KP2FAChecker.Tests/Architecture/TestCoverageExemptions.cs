using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace KP2FAChecker.Tests.Architecture
{
    /// <summary>
    /// Explicit, documented exemptions from the "every production class needs a corresponding
    /// &lt;Class&gt;Tests class" guard (see <see cref="ArchitectureGuidelinesTests"/>).
    ///
    /// <see cref="Entries"/> only carries exemptions that cannot be expressed as a structural
    /// rule and therefore require a named type + a reason — see the Ausnahme-Mapping table in the
    /// F-N story (CLAUDE.local.md) for "PluginIcon".
    ///
    /// Structural exemptions (compiler-generated, IsExternalInit, PluginVersion, AssemblyInfo,
    /// *Ext suffix, enums, delegates, WinForms Forms/UserControls) are convention rules evaluated
    /// directly in <see cref="IsExempt"/> and are NOT duplicated as list entries.
    ///
    /// <see cref="SharedNamespaceExemption"/> documents the F-N-specific, namespace-wide exemption:
    /// unlike the KPPasskeyChecker mirror (P-N), the needs-tests guard here is scoped to
    /// KP2FAChecker.* only (see <see cref="ArchitectureGuidelinesTests.IsInScope"/>), so
    /// KeeRadar.Shared.* never reaches <see cref="IsExempt"/> in the first place. This constant
    /// exists purely so the exemption is VISIBLE and reported by
    /// <see cref="TestCoverageExemptionsTests"/> (Scenario 9) rather than being an invisible
    /// side-effect of the scope filter.
    ///
    /// Every entry MUST carry a non-empty reason and MUST reference a type that still exists —
    /// both enforced by <see cref="TestCoverageExemptionsTests"/> (Scenario 9).
    /// </summary>
    internal static class TestCoverageExemptions
    {
        /// <summary>
        /// F-N decision 2: the entire KeeRadar.Shared.* namespace is out of scope for the
        /// needs-tests guard in this test project. Shared is a verbatim copy from KPPasskeyChecker
        /// (the canonical source) and is tested exhaustively in KPPasskeyChecker.Tests; testing the
        /// synchronized copy again here would be a pointless duplicate. This is enforced
        /// structurally via <see cref="ArchitectureGuidelinesTests.IsInScope"/>, not via
        /// <see cref="IsExempt"/> — the tuple below exists only to make the exemption visible in
        /// the Scenario-9 report.
        /// </summary>
        public static readonly (string NamespacePattern, string Reason) SharedNamespaceExemption =
            (
                "KeeRadar.Shared.*",
                "Verbatim copy from KPPasskeyChecker (canonical source); the entire namespace is " +
                "tested exclusively in KPPasskeyChecker.Tests to avoid double-testing a " +
                "synchronized copy (see F-N decision 2 / Ausnahme-Mapping). Excluded structurally " +
                "via the needs-tests guard's namespace scope, not per-type."
            );

        public static readonly IReadOnlyList<(string TypeFullName, string Reason)> Entries =
            new List<(string TypeFullName, string Reason)>
            {
                (
                    "KP2FAChecker.UI.PluginIcon",
                    "Static embedded-resource icon accessor without business logic; returns a " +
                    "bundled Image/Icon only (see F-N Ausnahme-Mapping)."
                ),
            };

        /// <summary>
        /// Grandfathered baseline: production classes that already existed before v0.5.0 and have
        /// no unit tests yet. They are accepted as TECHNICAL DEBT — the needs-tests guard does not
        /// require tests for them (yet). Full coverage is a backlog item (Story F-O, mirroring P-O,
        /// to be estimated via /po and then implemented via /ship).
        ///
        /// This baseline is a RATCHET: it may only shrink. Per the "touch it -&gt; test it" rule,
        /// when one of these files is next modified, add its &lt;Class&gt;Tests and REMOVE the
        /// entry here — <see cref="TestCoverageExemptionsTests"/> fails if a grandfathered class
        /// already has a test (graduated) or no longer exists (stale).
        ///
        /// Populated in the Story F-N TDD-step-2 (GREEN) hand-off: TfaColumnProvider is tested for
        /// real (see <see cref="KP2FAChecker.Tests.UI.TfaColumnProviderTests"/>) and therefore does
        /// NOT appear here; the remaining pre-existing KP2FAChecker.* classes are grandfathered as
        /// pre-0.5.0 technical debt (backlog Story F-O).
        /// </summary>
        public static readonly IReadOnlyList<string> Grandfathered = new List<string>
        {
            "KP2FAChecker.Data.TfaApiClient",
            "KP2FAChecker.Data.TfaDataResult",
            "KP2FAChecker.Data.TfaDirectory",
            "KP2FAChecker.Data.TfaDirectoryService",
            "KP2FAChecker.Data.TfaEndpoints",
            "KP2FAChecker.Data.TfaEntry",
            "KP2FAChecker.Data.TfaEntryMapper",
            "KP2FAChecker.Data.TfaMethods",
            "KP2FAChecker.Settings.TfaSettingsStore",
            "KP2FAChecker.UI.TfaDetailModelBuilder",
        };

        /// <summary>True if <paramref name="t"/> is a grandfathered pre-0.5.0 technical-debt class.</summary>
        public static bool IsGrandfathered(Type t) => Grandfathered.Contains(t.FullName);

        /// <summary>
        /// True if <paramref name="t"/> is exempt from the needs-tests guard — either via a
        /// structural convention rule or via an explicit <see cref="Entries"/> listing.
        /// </summary>
        public static bool IsExempt(Type t)
        {
            // Compiler-generated types, closures, &lt;PrivateImplementationDetails&gt;.
            if (t.IsDefined(typeof(CompilerGeneratedAttribute), false) || t.Name.IndexOf('<') >= 0)
            {
                return true;
            }

            // Polyfill helper: System.Runtime.CompilerServices.IsExternalInit
            if (t.Namespace == "System.Runtime.CompilerServices")
            {
                return true;
            }

            // Version/meta constants: exact class names PluginVersion / AssemblyInfo.
            if (t.Name == "PluginVersion" || t.Name == "AssemblyInfo")
            {
                return true;
            }

            // KeePass entry points: class name ends with "Ext".
            if (t.Name.EndsWith("Ext", StringComparison.Ordinal))
            {
                return true;
            }

            // Enums and delegates carry no behaviour to unit-test.
            if (t.IsEnum || typeof(Delegate).IsAssignableFrom(t))
            {
                return true;
            }

            // WinForms UI (Forms / user controls): visual/event-driven, not unit-testable in
            // isolation without a UI harness (covers e.g. TfaSettingsForm).
            if (typeof(Form).IsAssignableFrom(t) || typeof(UserControl).IsAssignableFrom(t))
            {
                return true;
            }

            // Explicit, documented exemptions (see Entries above).
            if (Entries.Any(e => e.TypeFullName == t.FullName))
            {
                return true;
            }

            return false;
        }
    }
}
