using System;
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
    /// TDD (ROT — QA-Gate step 1, Story F-S, "Haertung der ArchUnit-Guards"). Structural mirror of
    /// KPPasskeyChecker's Story P-S (docs\archunit-rules-assessment_2026-07-03.md Section 4 in the
    /// sibling repo / CLAUDE.local.md Story F-S here), namespaces mapped to `KP2FAChecker.*`. These
    /// tests define the three additive guards BEFORE the coder implements the guard/helper logic.
    /// They are currently RED by construction:
    ///
    ///   - <see cref="ArchitectureHardeningGuidelines"/> (the production-side guard helper class
    ///     this file expects) does not exist yet -&gt; this file fails to COMPILE until the coder
    ///     introduces it. That is the intended state right now.
    ///
    /// API note (verified against the REAL installed TngTech.ArchUnitNET 0.13.3 /
    /// TngTech.ArchUnitNET.xUnit 0.13.3 assemblies via a throwaway reflection probe, not against
    /// docs\archunitnet-reference.md alone, which does not enumerate every exception type — same
    /// verification done for the KPPasskeyChecker/P-S mirror):
    ///   - `IArchRule.Check(Architecture)` throws <see cref="ArchUnitNET.xUnit.FailedArchRuleException"/>
    ///     on violation (assembly `ArchUnitNET.xUnit`) — there is NO
    ///     `ArchUnitNET.Fluent.Exceptions.ArchitectureViolationException` in this package version.
    ///   - `Types().That()` returns `GivenTypesThat` (namespace
    ///     `ArchUnitNET.Fluent.Syntax.Elements.Types`), exposing `ResideInNamespaceMatching` ->
    ///     `GivenTypesConjunction` -> `.Or()`/`.And()` -> back to `GivenTypesThat` — so
    ///     `.ResideInNamespaceMatching(a).Or().ResideInNamespaceMatching(b)` compiles (confirmed).
    ///   - `Interfaces(bool includeReferenced = false)` takes a bool parameter (not parameterless).
    ///
    /// IMPORTANT — internal consistency of the two Architecture-derived scenarios per Fluent guard
    /// (Guard 1 / Guard 3a): a SINGLE `IArchRule` evaluated against a SINGLE `Architecture` cannot
    /// simultaneously be "green against real code" and "throws against the fixture". This file
    /// therefore requires the coder to build TWO Architecture instances (identical pattern to the
    /// KPPasskeyChecker/P-S mirror):
    ///   - `ArchitectureHardeningGuidelines.ProductionOnlyArchitecture` — loaded from ONLY the
    ///     production assembly (typeof(KP2FAChecker.KP2FACheckerExt).Assembly). Used for the
    ///     "green against real code" assertions (Szenarien 1, 6).
    ///   - `ArchitectureHardeningGuidelines.ProductionAndTestArchitecture` — loaded from BOTH the
    ///     production assembly AND the test assembly (typeof(ArchitectureHardeningGuidelinesTests)
    ///     .Assembly). Used exclusively for the ROT-proof assertions (Szenarien 2, 7).
    /// The two rule OBJECTS (`DataMustNotDependOnUiRule`, `InterfacesStartWithIRule`) are the same
    /// IArchRule instances in both cases — only the Architecture passed to `.Check(...)` differs.
    ///
    /// Guard 2 (async void) and Guard 3b (Form suffix) do NOT have this problem — see the
    /// KPPasskeyChecker/P-S mirror's class remarks for the full reasoning (list-returning scans
    /// naturally satisfy both green-real-code and catches-fixture assertions from one pass).
    ///
    /// Namespace-scope note (F-N decision 2, carried over here): `KeeRadar.Shared.*` is entirely
    /// out of scope for ALL THREE guards in this repo — Guard 1's namespace filter targets only
    /// `^KP2FAChecker\.Data`, never touching `KeeRadar.Shared.*` (which is owned/tested exclusively
    /// in KPPasskeyChecker.Tests, see F-N). This differs slightly in wording from the
    /// KPPasskeyChecker/P-S mirror (which carves out a specific `KeeRadar.Shared.KeePassUi`
    /// exception within a broader Shared-inclusive Architecture) — here the ENTIRE Shared
    /// namespace is simply never a Guard-1 target, which is the stronger and simpler guarantee.
    ///
    /// What the coder must build (GREEN step) — see also the XML doc on each fixture in
    /// Architecture\Fixtures\*.cs for the exact expectations:
    ///
    /// 1. A production-side helper class `ArchitectureHardeningGuidelines` (this test file's
    ///    `using` surface expects it to expose the below static members). Suggested location: a
    ///    new file `Architecture\ArchitectureHardeningGuidelines.cs` alongside the existing
    ///    `ArchitectureGuidelines.cs` (NOT editing that pre-existing file — keep the F-N guard
    ///    untouched, additive only, per Immutable-Core).
    ///
    /// 2. Guard 1 (Layering Data.* &#8869; UI) — ArchUnitNET-Fluent:
    ///    <code>
    ///    IArchRule DataMustNotDependOnUiRule =
    ///        Types().That().ResideInNamespaceMatching("^KP2FAChecker\\.Data")
    ///            .Should().NotDependOnAny(
    ///                Types().That().ResideInNamespaceMatching("^System\\.Windows\\.Forms")
    ///                    .Or().ResideInNamespaceMatching("^KP2FAChecker\\.UI"))
    ///            .Because("Data layer must stay UI-agnostic.");
    ///    </code>
    ///    Evaluate this SAME rule object against `ProductionOnlyArchitecture` (Szenario 1, must
    ///    pass silently) and against `ProductionAndTestArchitecture` (Szenario 2, must throw
    ///    `FailedArchRuleException` naming `RogueDataLayerType`, from
    ///    Fixtures\DataLayerUiLeakFixture.cs, namespace KP2FAChecker.Data, physically inside the
    ///    TEST assembly).
    ///
    /// 3. Guard 2 (Non-handler async void) — Reflection, scanning BOTH assemblies (production +
    ///    test):
    ///    <code>
    ///    var offenders = assemblies.SelectMany(a =&gt; a.GetTypes())
    ///        .SelectMany(t =&gt; t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic
    ///            | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
    ///        .Where(m =&gt; m.GetCustomAttribute&lt;AsyncStateMachineAttribute&gt;() != null
    ///                 &amp;&amp; m.ReturnType == typeof(void))
    ///        .Where(m =&gt; !IsWinFormsEventHandler(m))
    ///        .Select(m =&gt; m.DeclaringType.FullName + "." + m.Name)
    ///        .ToList();
    ///    </code>
    ///    `IsWinFormsEventHandler(MethodInfo m)` = exactly 2 parameters, parameter[0].ParameterType
    ///    == typeof(object), typeof(EventArgs).IsAssignableFrom(parameter[1].ParameterType). Must
    ///    keep `KP2FACheckerExt.OnSettingsMenuClick` and `TfaSettingsForm.OnRefreshNowClick` green
    ///    (both real `(object sender, EventArgs e)`). Must catch
    ///    `Fixtures.RogueFireAndForgetType.FireAndForgetSingleParameter` (1 param) and
    ///    `...FireAndForgetNoParameters` (0 params).
    ///
    /// 4. Guard 3a (Interface I-prefix) — ArchUnitNET-Fluent:
    ///    <code>
    ///    IArchRule InterfacesStartWithIRule =
    ///        Interfaces().Should().HaveNameStartingWith("I")
    ///            .Because("Interface naming convention.");
    ///    </code>
    ///    Same dual-Architecture split as Guard 1: `ProductionOnlyArchitecture` for the
    ///    green-today assertion (Szenario 6), `ProductionAndTestArchitecture` for the ROT-proof
    ///    (Szenario 7, must throw `FailedArchRuleException` naming
    ///    `RogueInterfaceWithoutIPrefix`).
    ///
    /// 5. Guard 3b (Real Form-derivations end with "Form") — Reflection, scanning BOTH
    ///    assemblies:
    ///    <code>
    ///    var offenders = assemblies.SelectMany(a =&gt; a.GetTypes())
    ///        .Where(t =&gt; typeof(System.Windows.Forms.Form).IsAssignableFrom(t)
    ///                 &amp;&amp; !t.Name.EndsWith("Form", StringComparison.Ordinal)
    ///                 &amp;&amp; t.Name.IndexOf(".Designer", StringComparison.Ordinal) &lt; 0)
    ///        .Select(t =&gt; t.FullName).ToList();
    ///    </code>
    ///    Must keep `TfaSettingsForm` and `KeeRadar.Shared.KeePassUi.EntryDetailForm` green.
    ///    Must catch `Fixtures.RogueDialogWithoutFormSuffix`.
    ///    Must NOT flag `TfaColumnProvider` / `PluginIcon` (neither derives from Form — same
    ///    basistyp-based rationale as the KPPasskeyChecker/P-S mirror's
    ///    PasskeyColumnProvider/PluginIcon/PasskeyDetailModelBuilder exclusion).
    ///
    /// Expected minimal static surface on the coder's `ArchitectureHardeningGuidelines` helper
    /// (SUGGESTION to keep this test file stable across the ROT-&gt;GREEN transition; the coder is
    /// free to name things differently as long as this test file's `using`s keep resolving — if
    /// renamed, update this test file in lockstep, per the "touch it -&gt; test it" ratchet):
    ///   - `ArchUnitNET.Domain.Architecture ArchitectureHardeningGuidelines.ProductionOnlyArchitecture`
    ///     (production assembly ONLY, built once, static readonly)
    ///   - `ArchUnitNET.Domain.Architecture ArchitectureHardeningGuidelines.ProductionAndTestArchitecture`
    ///     (production assembly + this test assembly, built once, static readonly)
    ///   - `IArchRule ArchitectureHardeningGuidelines.DataMustNotDependOnUiRule`
    ///   - `System.Text.RegularExpressions.Regex ArchitectureHardeningGuidelines.DataLayerNamespaceFilter`
    ///     (the same `^KP2FAChecker\.Data` pattern used inside `DataMustNotDependOnUiRule`, exposed
    ///     separately so Szenario 3 can assert the filter itself never matches
    ///     KeeRadar.Shared.* without needing the rule to throw)
    ///   - `IArchRule ArchitectureHardeningGuidelines.InterfacesStartWithIRule`
    ///   - `System.Collections.Generic.IReadOnlyList&lt;string&gt; ArchitectureHardeningGuidelines.FindNonHandlerAsyncVoidMethods()`
    ///     (scans BOTH the production assembly and the test assembly)
    ///   - `System.Collections.Generic.IReadOnlyList&lt;string&gt; ArchitectureHardeningGuidelines.FindRealFormsWithoutFormSuffix()`
    ///     (scans BOTH the production assembly and the test assembly)
    ///   - `bool ArchitectureHardeningGuidelines.IsWinFormsEventHandler(System.Reflection.MethodInfo m)`
    /// </summary>
    public class ArchitectureHardeningGuidelinesTests
    {
        // ---- Guard 1: Layering KP2FAChecker.Data.* must not depend on UI/WinForms ------------

        /// <summary>
        /// Szenario 1: green today. Real production KP2FAChecker.Data.* has no
        /// System.Windows.Forms using and no .UI.* reference — so the rule must run clean against
        /// the PRODUCTION-ONLY architecture (fixtures excluded by construction, see class remarks
        /// on the two-Architecture split).
        /// </summary>
        [Fact]
        public void Guard1_layering_rule_is_green_against_real_production_code()
        {
            ArchitectureHardeningGuidelines.DataMustNotDependOnUiRule
                .Check(ArchitectureHardeningGuidelines.ProductionOnlyArchitecture);
        }

        /// <summary>
        /// Szenario 2 (ROT-proof): the synthetic fixture
        /// Fixtures.DataLayerUiLeakFixture.cs (namespace KP2FAChecker.Data, physically in the test
        /// assembly) depends on both System.Windows.Forms.MessageBox and
        /// KP2FAChecker.UI.TfaColumnProvider. Checked against the PRODUCTION+TEST architecture (see
        /// class remarks), the layering rule must catch it and the real thrown type is
        /// ArchUnitNET.xUnit.FailedArchRuleException (verified against the installed 0.13.3
        /// assembly — NOT ArchUnitNET.Fluent.Exceptions.ArchitectureViolationException, which does
        /// not exist in this package).
        /// </summary>
        [Fact]
        public void Guard1_layering_test_catches_Data_to_UI_violation()
        {
            var ex = Assert.Throws<FailedArchRuleException>(() =>
                ArchitectureHardeningGuidelines.DataMustNotDependOnUiRule
                    .Check(ArchitectureHardeningGuidelines.ProductionAndTestArchitecture));

            Assert.Contains("RogueDataLayerType", ex.Message, StringComparison.Ordinal);
        }

        /// <summary>
        /// Szenario 3: KeeRadar.Shared.* (the entire namespace, including KeePassUi) is NOT in the
        /// Guard-1 scope at all — the rule only targets KP2FAChecker.Data.*, mirroring the F-N
        /// decision that the whole Shared namespace is owned/tested exclusively in
        /// KPPasskeyChecker.Tests. Asserted directly against the exposed `DataLayerNamespaceFilter`
        /// regex (no need to run the throwing rule for this check) so a future accidental
        /// widening of the filter is caught.
        /// </summary>
        [Fact]
        public void Guard1_layering_rule_does_not_target_Shared_namespace()
        {
            bool sharedInScope = ArchitectureHardeningGuidelines.ProductionOnlyArchitecture
                .Classes
                .Where(c => c.FullName.StartsWith("KeeRadar.Shared.", StringComparison.Ordinal))
                .Any(c => ArchitectureHardeningGuidelines.DataLayerNamespaceFilter.IsMatch(c.FullName));

            Assert.False(
                sharedInScope,
                "Guard 1's Data-layer namespace filter must never match KeeRadar.Shared.*.");
        }

        // ---- Guard 2: non-handler async void ---------------------------------------------------

        /// <summary>
        /// Szenario 4: green today. The two real async void methods
        /// (KP2FACheckerExt.OnSettingsMenuClick, TfaSettingsForm.OnRefreshNowClick) both have the
        /// real WinForms handler signature (object sender, EventArgs e) and must be whitelisted,
        /// i.e. NOT reported as offenders.
        /// </summary>
        [Fact]
        public void Guard2_async_void_rule_is_green_against_real_event_handlers()
        {
            var offenders = ArchitectureHardeningGuidelines.FindNonHandlerAsyncVoidMethods();

            Assert.DoesNotContain(offenders, o => o.Contains("OnSettingsMenuClick"));
            Assert.DoesNotContain(offenders, o => o.Contains("OnRefreshNowClick"));
        }

        /// <summary>
        /// Szenario 5 (ROT-proof): Fixtures.RogueFireAndForgetType has two async void methods with
        /// non-handler signatures (1 parameter, and 0 parameters respectively) — both must be
        /// reported by name.
        /// </summary>
        [Fact]
        public void Guard2_async_void_test_catches_non_handler_violation()
        {
            var offenders = ArchitectureHardeningGuidelines.FindNonHandlerAsyncVoidMethods();

            Assert.Contains(offenders, o => o.Contains("RogueFireAndForgetType.FireAndForgetSingleParameter"));
            Assert.Contains(offenders, o => o.Contains("RogueFireAndForgetType.FireAndForgetNoParameters"));
        }

        /// <summary>
        /// Documents the exact whitelist contract for IsWinFormsEventHandler so the coder's
        /// predicate is unambiguous: exactly 2 parameters, first is exactly `object`, second is
        /// EventArgs or a type derived from EventArgs.
        /// </summary>
        [Theory]
        [InlineData("OnSettingsMenuClick", true)]
        [InlineData("OnRefreshNowClick", true)]
        public void Guard2_IsWinFormsEventHandler_whitelists_real_handlers(string methodName, bool expected)
        {
            MethodInfo handler = FindRealHandlerMethodForDocumentation(methodName);
            Assert.NotNull(handler);
            Assert.Equal(expected, ArchitectureHardeningGuidelines.IsWinFormsEventHandler(handler));
        }

        private static MethodInfo FindRealHandlerMethodForDocumentation(string methodName)
        {
            Assembly productionAssembly = typeof(KP2FAChecker.KP2FACheckerExt).Assembly;
            return productionAssembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic
                    | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .FirstOrDefault(m => m.Name == methodName);
        }

        // ---- Guard 3a: interfaces start with "I" ------------------------------------------------

        /// <summary>
        /// Szenario 6: green today. ILocalCache (and every other production interface) already
        /// starts with "I". Checked against PRODUCTION-ONLY architecture (see class remarks).
        /// </summary>
        [Fact]
        public void Guard3a_interface_naming_rule_is_green_against_real_production_code()
        {
            ArchitectureHardeningGuidelines.InterfacesStartWithIRule
                .Check(ArchitectureHardeningGuidelines.ProductionOnlyArchitecture);
        }

        /// <summary>
        /// Szenario 7 (ROT-proof): Fixtures.RogueInterfaceWithoutIPrefix violates the naming rule
        /// and must be named in the failure. Checked against PRODUCTION+TEST architecture (see
        /// class remarks). Real thrown type verified against the installed 0.13.3 assembly:
        /// ArchUnitNET.xUnit.FailedArchRuleException.
        /// </summary>
        [Fact]
        public void Guard3a_interface_naming_test_catches_missing_I_prefix()
        {
            var ex = Assert.Throws<FailedArchRuleException>(() =>
                ArchitectureHardeningGuidelines.InterfacesStartWithIRule
                    .Check(ArchitectureHardeningGuidelines.ProductionAndTestArchitecture));

            Assert.Contains("RogueInterfaceWithoutIPrefix", ex.Message, StringComparison.Ordinal);
        }

        // ---- Guard 3b: real Form-derivations end with "Form" ------------------------------------

        /// <summary>
        /// Szenario 8: green today. TfaSettingsForm and KeeRadar.Shared.KeePassUi.EntryDetailForm
        /// are the only real System.Windows.Forms.Form derivations and both already end with
        /// "Form".
        /// </summary>
        [Fact]
        public void Guard3b_form_suffix_rule_is_green_against_real_production_code()
        {
            var offenders = ArchitectureHardeningGuidelines.FindRealFormsWithoutFormSuffix();

            Assert.DoesNotContain(offenders, o => o.Contains("TfaSettingsForm"));
            Assert.DoesNotContain(offenders, o => o.Contains("EntryDetailForm"));
        }

        /// <summary>
        /// Szenario 9: non-Form .UI.* classes (TfaColumnProvider / PluginIcon) must NEVER be
        /// flagged by the Form-suffix guard — it checks the base type
        /// (System.Windows.Forms.Form), not the namespace. Mirrors the RF1(a) verdict in the
        /// KPPasskeyChecker assessment applied to this repo's equivalent non-Form UI classes.
        /// </summary>
        [Fact]
        public void Guard3b_form_suffix_rule_does_not_flag_non_Form_UI_classes()
        {
            var offenders = ArchitectureHardeningGuidelines.FindRealFormsWithoutFormSuffix();

            Assert.DoesNotContain(offenders, o => o.Contains("TfaColumnProvider"));
            Assert.DoesNotContain(offenders, o => o.Contains("PluginIcon"));
        }

        /// <summary>
        /// Szenario 7/RED-proof counterpart for 3b: Fixtures.RogueDialogWithoutFormSuffix is a
        /// real Form derivation whose name does NOT end with "Form" and must be reported.
        /// </summary>
        [Fact]
        public void Guard3b_form_suffix_test_catches_real_Form_without_suffix()
        {
            var offenders = ArchitectureHardeningGuidelines.FindRealFormsWithoutFormSuffix();

            Assert.Contains(offenders, o => o.Contains("RogueDialogWithoutFormSuffix"));
        }

        // ---- Guard 4 (N1): UI must not depend on raw PGP internals ----------------------------

        /// <summary>
        /// TDD (ROT — QA-Gate step 1, fourth hardening guard N1, additive to Story F-S).
        /// Structural mirror of KPPasskeyChecker's Guard 4 (P-S mirror, see
        /// ..\KPPasskeyChecker\docs\archunit-rules-assessment_2026-07-03.md Section 5.2),
        /// namespaces mapped to KP2FAChecker.*. This test references the NOT-YET-EXISTING
        /// <c>ArchitectureHardeningGuidelines.UiMustNotDependOnRawPgpRule</c> member -&gt; this file
        /// fails to COMPILE (CS0117/CS0103) until the coder introduces it. That is the intended
        /// state right now.
        ///
        /// Green-today assertion: real production code has NO UI type (neither
        /// KeeRadar.Shared.KeePassUi.* nor KP2FAChecker.UI.*) depending on any type in
        /// KeeRadar.Shared.Pgp except the result DTO PgpVerificationResult (verified in the
        /// KPPasskeyChecker assessment: the only real PGP consumer is a .Data-layer API client;
        /// same layering applies here to KP2FAChecker.Data.TfaApiClient). Must therefore run clean
        /// against ProductionOnlyArchitecture (fixtures excluded by construction, see class remarks
        /// on the two-Architecture split used already by Guard 1 and Guard 3a).
        ///
        /// Expected rule shape for the coder's GREEN step (ArchUnitNET-Fluent,
        /// <c>DoNotHaveName</c> verified present in the installed 0.13.3 assembly):
        /// <code>
        /// IArchRule UiMustNotDependOnRawPgpRule =
        ///     Types().That()
        ///         .ResideInNamespaceMatching("^KeeRadar\\.Shared\\.KeePassUi")
        ///         .Or().ResideInNamespaceMatching("^KP2FAChecker\\.UI")
        ///         .Should().NotDependOnAny(
        ///             Types().That().ResideInNamespaceMatching("^KeeRadar\\.Shared\\.Pgp")
        ///                 .And().DoNotHaveName("PgpVerificationResult"))
        ///         .Because("UI consumes only the PgpVerificationResult DTO, never the crypto internals.");
        /// </code>
        /// Both UI layers are in scope simultaneously (Shared-KeePassUi AND plugin-.UI) —
        /// identical scope-fix rationale as the KPPasskeyChecker/P-S mirror. <c>PgpVerificationResult</c>
        /// (the result DTO) is the sole exemption.
        /// </summary>
        [Fact]
        public void Guard4_ui_pgp_isolation_rule_is_green_against_real_production_code()
        {
            ArchitectureHardeningGuidelines.UiMustNotDependOnRawPgpRule
                .Check(ArchitectureHardeningGuidelines.ProductionOnlyArchitecture);
        }

        /// <summary>
        /// ROT-proof counterpart: the permanent synthetic fixture
        /// Fixtures.UiPgpLeakFixture.cs (namespace KP2FAChecker.UI, physically inside the TEST
        /// assembly) declares <c>RogueUiPgpConsumer</c>, which references
        /// <c>KeeRadar.Shared.Pgp.OpenPgpSignatureVerifier</c> directly (not the exempted
        /// <c>PgpVerificationResult</c> DTO). Checked against the PRODUCTION+TEST architecture (see
        /// class remarks), the guard must catch it. The real thrown type is
        /// ArchUnitNET.xUnit.FailedArchRuleException (same verified exception type as every other
        /// guard in this file).
        /// </summary>
        [Fact]
        public void Guard4_ui_pgp_isolation_test_catches_ui_to_raw_pgp_violation()
        {
            var ex = Assert.Throws<FailedArchRuleException>(() =>
                ArchitectureHardeningGuidelines.UiMustNotDependOnRawPgpRule
                    .Check(ArchitectureHardeningGuidelines.ProductionAndTestArchitecture));

            Assert.Contains("RogueUiPgpConsumer", ex.Message, StringComparison.Ordinal);
        }
    }
}
