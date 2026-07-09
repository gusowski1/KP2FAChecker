using System.Windows.Forms;
using KP2FAChecker.UI;

namespace KP2FAChecker.Tests.Architecture.Fixtures
{
    /// <summary>
    /// RED-NACHWEIS-FIXTURE (Guard 1: Data.* &#8869; UI).
    ///
    /// Diese Klasse existiert AUSSCHLIESSLICH als Testfixture fuer
    /// <see cref="ArchitectureHardeningGuidelinesTests.Guard1_layering_test_catches_Data_to_UI_violation"/>.
    /// Sie ist KEIN Produktivcode und wird NICHT in KP2FAChecker.dll/.plgx geshippt (liegt im
    /// Testprojekt, nicht unter src\KP2FAChecker\).
    ///
    /// Simuliert absichtlich eine Verletzung der Schichtgrenze "Data.* darf nicht von
    /// System.Windows.Forms oder KP2FAChecker.UI.* abhaengen": referenziert MessageBox
    /// (System.Windows.Forms) UND TfaColumnProvider (KP2FAChecker.UI.*).
    ///
    /// WICHTIG fuer den coder (GREEN-Schritt) — siehe das strukturell identische Pendant in
    /// KPPasskeyChecker fuer die vollstaendige Begruendung: der Guard muss die
    /// ArchUnitNET-Architecture zusaetzlich zur ProductionAssembly auch aus der Testassembly
    /// laden (new ArchLoader().LoadAssemblies(ProductionAssembly, TestAssembly).Build() mit
    /// TestAssembly = typeof(ArchitectureHardeningGuidelinesTests).Assembly), NUR fuer die
    /// ROT-Nachweis-Architecture (ProductionAndTestArchitecture) — die Green-Architecture
    /// (ProductionOnlyArchitecture) bleibt production-only. Diese Fixture nutzt bewusst den
    /// PRODUCTION-Namespace "KP2FAChecker.Data" als literalen String-Namespace (siehe
    /// Namespace-Deklaration unten: die Klasse liegt physisch im Testprojekt, deklariert sich
    /// aber im Namespace "KP2FAChecker.Data" hinein), damit der reale, ungeaenderte Guard 1
    /// (ResideInNamespaceMatching("^KP2FAChecker\.Data")) ohne Sonderfall-Logik zuschlaegt.
    /// </summary>
    public static class DataLayerUiLeakFixtureMarker
    {
        public const string Purpose =
            "TDD ROT-Nachweis fuer Guard 1 (Data.* darf nicht von UI/WinForms abhaengen).";
    }
}

namespace KP2FAChecker.Data
{
    // ACHTUNG: Dieser Namespace-Block liegt physisch in der Testprojekt-Datei
    // Architecture\Fixtures\DataLayerUiLeakFixture.cs (KP2FAChecker.Tests), NICHT unter
    // src\KP2FAChecker\Data\. Er wird daher NIE Teil von KP2FAChecker.dll/.plgx (siehe
    // Klassendoku oben). Die absichtliche Namespace-Wahl "KP2FAChecker.Data" ist noetig, damit
    // Guard 1 (ResideInNamespaceMatching("^KP2FAChecker\.Data")) diese Fixture ueberhaupt in
    // seinen Pruefbereich aufnimmt, sobald der coder die Architecture zusaetzlich aus der
    // Testassembly laedt (siehe DataLayerUiLeakFixtureMarker-Doku).
    internal sealed class RogueDataLayerType
    {
        // Verletzung A: direkte Abhaengigkeit von System.Windows.Forms.
        public void ShowRogueMessageBox()
        {
            MessageBox.Show("This must never compile-time-depend from Data.* in production.");
        }

        // Verletzung B: direkte Abhaengigkeit von KP2FAChecker.UI.*.
        // CS0649 ist absichtlich unterdrueckt: der Guard prueft den DEKLARIERTEN TYP des Feldes
        // (die Typ-Abhaengigkeit), nicht seinen Laufzeitwert -- das Feld bleibt daher bewusst
        // unzugewiesen.
#pragma warning disable CS0649
        public TfaColumnProvider RogueUiReference;
#pragma warning restore CS0649
    }
}
