using KeeRadar.Shared.Pgp;

namespace KP2FAChecker.Tests.Architecture.Fixtures
{
    /// <summary>
    /// RED-NACHWEIS-FIXTURE (Guard 4: UI &#8869; rohe PGP-Interna). Structural mirror of
    /// KPPasskeyChecker's UiPgpLeakFixture, namespace mapped to KP2FAChecker.UI.
    ///
    /// Diese Klasse liegt AUSSCHLIESSLICH im Testprojekt fuer
    /// <see cref="ArchitectureHardeningGuidelinesTests.Guard4_ui_pgp_isolation_test_catches_ui_to_raw_pgp_violation"/>
    /// und wird NIE in KP2FAChecker.dll/.plgx geshippt (liegt im Testprojekt, nicht unter
    /// src\KP2FAChecker\UI\).
    ///
    /// Simuliert absichtlich eine Verletzung der Isolationsgrenze "UI (KP2FAChecker.UI.* UND
    /// KeeRadar.Shared.KeePassUi.*) darf nicht von den rohen PGP-Interna
    /// (OpenPgpSignatureVerifier / PgpPacketReader / OpenPgpRsaPublicKey aus KeeRadar.Shared.Pgp)
    /// abhaengen — nur das Ergebnis-DTO PgpVerificationResult ist erlaubt": referenziert
    /// OpenPgpSignatureVerifier direkt aus einem simulierten Plugin-UI-Namespace.
    ///
    /// WICHTIG fuer den coder (GREEN-Schritt): identisches Muster wie
    /// Fixtures\DataLayerUiLeakFixture.cs (Guard 1) — diese Fixture deklariert sich absichtlich im
    /// PRODUCTION-Namespace "KP2FAChecker.UI" (siehe Namespace-Deklaration unten: die Klasse liegt
    /// physisch im Testprojekt, deklariert sich aber in den Namespace "KP2FAChecker.UI" hinein),
    /// damit der neue Guard 4 (ResideInNamespaceMatching("^KP2FAChecker\.UI") .Or()
    /// ResideInNamespaceMatching("^KeeRadar\.Shared\.KeePassUi")) ohne Sonderfall-Logik zuschlaegt,
    /// sobald die Architecture zusaetzlich aus der Testassembly geladen wird
    /// (ArchitectureHardeningGuidelines.ProductionAndTestArchitecture, identisches Zwei-Architecture-
    /// Muster wie bei den Guards 1 und 3a).
    /// </summary>
    public static class UiPgpLeakFixtureMarker
    {
        // Marker-Konstante, damit dieser Fixture-Zweck auch ohne den Klassenkommentar oben
        // unmissverstaendlich bleibt, falls die Datei isoliert betrachtet wird.
        public const string Purpose =
            "TDD ROT-Nachweis fuer Guard 4 (UI darf nicht von rohen PGP-Interna abhaengen; " +
            "PgpVerificationResult ist als Ergebnis-DTO ausgenommen).";
    }
}

namespace KP2FAChecker.UI
{
    // ACHTUNG: Dieser Namespace-Block liegt physisch in der Testprojekt-Datei
    // Architecture\Fixtures\UiPgpLeakFixture.cs (KP2FAChecker.Tests), NICHT unter
    // src\KP2FAChecker\UI\. Er wird daher NIE Teil von KP2FAChecker.dll/.plgx (siehe Klassendoku
    // oben). Die absichtliche Namespace-Wahl "KP2FAChecker.UI" ist noetig, damit Guard 4
    // (ResideInNamespaceMatching("^KP2FAChecker\.UI")) diese Fixture ueberhaupt in seinen
    // Pruefbereich aufnimmt, sobald der coder die Architecture zusaetzlich aus der Testassembly
    // laedt (siehe UiPgpLeakFixtureMarker-Doku).
    internal sealed class RogueUiPgpConsumer
    {
        // Verletzung: direkte Abhaengigkeit von einem rohen PGP-Interna-Typ
        // (KeeRadar.Shared.Pgp.OpenPgpSignatureVerifier) aus einem UI-Typ. PgpVerificationResult
        // (das Ergebnis-DTO) waere erlaubt gewesen -- diese Fixture nutzt bewusst den verbotenen
        // Verifier-Typ, nicht das DTO.
        // CS0649 ist absichtlich unterdrueckt: der Guard prueft den DEKLARIERTEN TYP des Feldes
        // (die Typ-Abhaengigkeit), nicht seinen Laufzeitwert -- das Feld bleibt daher bewusst
        // unzugewiesen.
#pragma warning disable CS0649
        public OpenPgpSignatureVerifier RogueVerifierReference;
#pragma warning restore CS0649
    }
}
