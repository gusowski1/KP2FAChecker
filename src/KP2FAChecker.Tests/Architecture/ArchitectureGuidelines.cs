using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.Loader;
using ArchUnitNET.xUnit;
using Xunit;
using Type = System.Type;
using Assembly = System.Reflection.Assembly;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace KP2FAChecker.Tests.Architecture
{
    /// <summary>
    /// Architecture conformance guard for KP2FAChecker (Story F-N).
    ///
    /// Two rules:
    ///   1. Needs-Tests-Guard: every production, non-exempt class in KP2FAChecker.* must have a
    ///      corresponding &lt;Class&gt;Tests class in this test assembly. Unlike the KPPasskeyChecker
    ///      mirror (P-N), the guard scope here is deliberately NARROWED to KP2FAChecker.* only —
    ///      KeeRadar.Shared.* is a verbatim copy from KPPasskeyChecker (the canonical source) and is
    ///      already tested exhaustively in KPPasskeyChecker.Tests; testing it again here would be a
    ///      pointless duplicate of a synchronized copy (F-N decision 2).
    ///   2. Layering hardening: KeeRadar.Shared.* must never depend on KP2FAChecker.* (F-N decision 4
    ///      / Scenario 10) — same direction as the KPPasskeyChecker mirror.
    /// </summary>
    public class ArchitectureGuidelinesTests
    {
        // The plugin assembly has Shared compiled in (glob include in KP2FAChecker.csproj), so
        // loading it alone is enough to analyze both KP2FAChecker.* and KeeRadar.Shared.* for the
        // layering rule. Only KP2FAChecker.* is in scope for the needs-tests guard (see above).
        private static readonly Assembly ProductionAssembly =
            typeof(KP2FAChecker.KP2FACheckerExt).Assembly;

        // ArchUnit reads IL via Cecil, so the layering rule does not need KeePass.exe resolved
        // at runtime — more robust than reflection for dependency analysis.
        private static readonly ArchUnitNET.Domain.Architecture Architecture =
            new ArchLoader().LoadAssemblies(ProductionAssembly).Build();

        /// <summary>
        /// Scenario 3/4/5: every production, non-exempt class in KP2FAChecker.* must have a
        /// corresponding &lt;Class&gt;Tests class in this test assembly. Uses reflection (full
        /// System.Type surface) rather than the ArchUnit domain model so that exemptions can reason
        /// about base types (WinForms), enums, delegates, etc. KeeRadar.Shared.* is intentionally
        /// OUT of scope here (F-N decision 2 — see class remarks and Scenario 3 "no error for a new
        /// Shared class").
        /// </summary>
        [Fact]
        public void Every_production_class_has_a_corresponding_test_class()
        {
            var testTypeNames = new HashSet<string>(
                typeof(ArchitectureGuidelinesTests).Assembly.GetTypes().Select(t => t.Name));

            var missing = GetProductionTypes()
                .Where(t => t.IsClass && !t.IsNested)
                .Where(IsInScope)
                .Where(t => !TestCoverageExemptions.IsExempt(t))
                .Where(t => !TestCoverageExemptions.IsGrandfathered(t)) // pre-0.5.0 debt (backlog F-O)
                .Where(t => !testTypeNames.Contains(t.Name + "Tests"))
                .Select(t => t.FullName)
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToList();

            Assert.True(
                missing.Count == 0,
                "Production classes without a <Name>Tests class:" + Environment.NewLine
                    + "  " + string.Join(Environment.NewLine + "  ", missing));
        }

        /// <summary>
        /// Scenario 10: KeeRadar.Shared.* must never depend on KP2FAChecker.* — layering hardening
        /// enforced at test time.
        /// </summary>
        [Fact]
        public void Shared_must_not_depend_on_plugin_code()
        {
            IArchRule rule = Types()
                .That()
                .ResideInNamespaceMatching("^KeeRadar\\.Shared")
                .Should()
                .NotDependOnAny(Types().That().ResideInNamespaceMatching("^KP2FAChecker"))
                .Because("Shared is plugin-agnostic infrastructure; it must not depend on plugin code.");

            rule.Check(Architecture);
        }

        // Guard scope is deliberately narrower than the KPPasskeyChecker mirror: only
        // KP2FAChecker.* needs a corresponding <Class>Tests class here. KeeRadar.Shared.* is
        // excluded entirely (not merely exempted per-type) — see TestCoverageExemptions for the
        // visible, reported justification (F-N decision 2 / Scenario 9).
        private static bool IsInScope(Type t)
        {
            string ns = t.Namespace ?? string.Empty;
            return ns == "KP2FAChecker" || ns.StartsWith("KP2FAChecker.", StringComparison.Ordinal);
        }

        // GetTypes() can throw if a KeePass-derived type fails to load; fall back to the types
        // that did load so the guard still runs (and never silently swallows a real gap).
        private static IEnumerable<Type> GetProductionTypes()
        {
            try
            {
                return ProductionAssembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                return ex.Types.Where(t => t != null);
            }
        }
    }
}
