using System.Threading.Tasks;

namespace KP2FAChecker.Tests.Architecture.Fixtures
{
    /// <summary>
    /// RED-NACHWEIS-FIXTURE (Story F-S, Guard 2: Nicht-Handler-<c>async void</c> verbieten).
    ///
    /// Diese Klasse liegt AUSSCHLIESSLICH im Testprojekt fuer
    /// <see cref="ArchitectureHardeningGuidelinesTests.Guard2_async_void_test_catches_non_handler_violation"/>
    /// und wird NIE in KP2FAChecker.dll/.plgx geshippt.
    ///
    /// Simuliert eine fire-and-forget-<c>async void</c>-Methode AUSSERHALB einer echten
    /// WinForms-Event-Handler-Signatur (die whitelisted 2-Parameter-Form
    /// "(object sender, EventArgs e)" fehlt hier absichtlich).
    ///
    /// WICHTIG fuer den coder (GREEN-Schritt): identisches Muster wie das KPPasskeyChecker-
    /// Pendant (Story P-S) — der Reflection-Scan muss zusaetzlich die Testassembly durchsuchen,
    /// damit diese Fixture erfasst wird.
    /// </summary>
    internal sealed class RogueFireAndForgetType
    {
        // Verletzung: async void, aber KEINE (object sender, EventArgs e)-Signatur -> darf nicht
        // von der IsWinFormsEventHandler-Whitelist erfasst werden. Ruft await auf, damit der
        // Compiler tatsaechlich eine Async-State-Machine erzeugt (AsyncStateMachineAttribute).
        private async void FireAndForgetSingleParameter(object onlyOneParameter)
        {
            await Task.Delay(1).ConfigureAwait(false);
        }

        // Zweite Verletzung, ganz ohne Parameter — deckt den Fall ab, dass ein
        // IsWinFormsEventHandler-Check evtl. nur auf Parameteranzahl != 2 statt auf Typen prueft.
        private async void FireAndForgetNoParameters()
        {
            await Task.Delay(1).ConfigureAwait(false);
        }
    }
}
