using System.Windows.Forms;
using KP2FAChecker.UI;

namespace KP2FAChecker.Tests.Architecture.Fixtures
{
    /// <summary>
    /// Permanent RED-proof fixture for the layering guard "Data.* must not depend on UI".
    ///
    /// It exists exclusively as a test fixture for
    /// <see cref="ArchitectureHardeningGuidelinesTests.Guard1_layering_test_catches_Data_to_UI_violation"/>.
    /// It is not production code and is never shipped in KP2FAChecker.dll/.plgx (it sits in the
    /// test project, not under src\KP2FAChecker\).
    ///
    /// It deliberately violates the boundary "Data.* must not depend on System.Windows.Forms or
    /// KP2FAChecker.UI.*" by referencing both MessageBox (System.Windows.Forms) and
    /// TfaColumnProvider (KP2FAChecker.UI.*).
    ///
    /// The type below deliberately declares itself into the production namespace
    /// "KP2FAChecker.Data" (it is physically part of the test project) so that the unmodified
    /// guard filter (ResideInNamespaceMatching("^KP2FAChecker\.Data")) matches it without any
    /// special-case logic. Only the RED-proof architecture
    /// (ArchitectureHardeningGuidelines.ProductionAndTestArchitecture) includes the test assembly;
    /// the green-path architecture (ProductionOnlyArchitecture) stays production-only.
    /// </summary>
    public static class DataLayerUiLeakFixtureMarker
    {
        public const string Purpose =
            "Permanent RED-proof fixture: the Data layer must not depend on UI/WinForms.";
    }
}

namespace KP2FAChecker.Data
{
    // NOTE: this namespace block physically lives in the test-project file
    // Architecture\Fixtures\DataLayerUiLeakFixture.cs (KP2FAChecker.Tests), NOT under
    // src\KP2FAChecker\Data\. It therefore never becomes part of KP2FAChecker.dll/.plgx
    // (see the type documentation above). The deliberate "KP2FAChecker.Data" namespace is what
    // brings this fixture into the guard's scope once the architecture is also loaded from the
    // test assembly.
    internal sealed class RogueDataLayerType
    {
        // Violation A: a direct dependency on System.Windows.Forms.
        public void ShowRogueMessageBox()
        {
            MessageBox.Show("This must never compile-time-depend from Data.* in production.");
        }

        // Violation B: a direct dependency on KP2FAChecker.UI.*.
        // CS0649 is suppressed deliberately: the guard inspects the field's DECLARED TYPE (the
        // type dependency), not its runtime value, so the field is intentionally left unassigned.
#pragma warning disable CS0649
        public TfaColumnProvider RogueUiReference;
#pragma warning restore CS0649
    }
}
