using KP2FAChecker.Data;
using KP2FAChecker.Settings;
using Xunit;

namespace KP2FAChecker.Tests.Settings
{
    /// <summary>
    /// Full public-surface coverage of <see cref="TfaSettingsStore"/> — all three settings,
    /// defaults, round-trip, and invalid/absent value handling. Backed by
    /// <see cref="FakePluginHost"/>, an in-memory fake of
    /// <c>KeePass.Plugins.IPluginHost</c> whose <c>CustomConfig</c> is a real
    /// <c>KeePass.App.Configuration.AceCustomConfig</c> instance (no KeePass process, no disk I/O).
    /// </summary>
    public class TfaSettingsStoreTests
    {
        // --- Scope --------------------------------------------------------------------------------

        [Fact]
        public void Scope_defaults_to_AnySupport_when_never_set()
        {
            TfaSettingsStore store = NewStore();
            Assert.Equal(TfaDataScope.AnySupport, store.Scope);
        }

        [Theory]
        [InlineData(TfaDataScope.AnySupport)]
        [InlineData(TfaDataScope.TotpOnly)]
        [InlineData(TfaDataScope.U2fOnly)]
        [InlineData(TfaDataScope.SmsOnly)]
        [InlineData(TfaDataScope.EmailOnly)]
        public void Scope_round_trips_every_enum_value(TfaDataScope scope)
        {
            TfaSettingsStore store = NewStore();
            store.Scope = scope;
            Assert.Equal(scope, store.Scope);
        }

        [Fact]
        public void Scope_falls_back_to_AnySupport_when_the_stored_value_is_not_a_valid_enum_name()
        {
            FakePluginHost host = new FakePluginHost();
            host.CustomConfig.SetString("KP2FAChecker.Scope", "TotallyBogusValue");

            TfaSettingsStore store = new TfaSettingsStore(host);

            Assert.Equal(TfaDataScope.AnySupport, store.Scope);
        }

        [Fact]
        public void Scope_falls_back_to_AnySupport_when_the_stored_value_is_empty()
        {
            FakePluginHost host = new FakePluginHost();
            host.CustomConfig.SetString("KP2FAChecker.Scope", string.Empty);

            TfaSettingsStore store = new TfaSettingsStore(host);

            Assert.Equal(TfaDataScope.AnySupport, store.Scope);
        }

        [Fact]
        public void Scope_persists_via_the_documented_CustomConfig_key()
        {
            FakePluginHost host = new FakePluginHost();
            TfaSettingsStore store = new TfaSettingsStore(host);

            store.Scope = TfaDataScope.U2fOnly;

            Assert.Equal("U2fOnly", host.CustomConfig.GetString("KP2FAChecker.Scope", null));
        }

        // --- RefreshIntervalHours -------------------------------------------------------------------

        [Fact]
        public void RefreshIntervalHours_defaults_to_24_when_never_set()
        {
            TfaSettingsStore store = NewStore();
            Assert.Equal(24, store.RefreshIntervalHours);
        }

        [Fact]
        public void RefreshIntervalHours_round_trips_a_positive_value()
        {
            TfaSettingsStore store = NewStore();
            store.RefreshIntervalHours = 6;
            Assert.Equal(6, store.RefreshIntervalHours);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-100)]
        public void RefreshIntervalHours_clamps_non_positive_values_up_to_1(int input)
        {
            TfaSettingsStore store = NewStore();
            store.RefreshIntervalHours = input;
            Assert.Equal(1, store.RefreshIntervalHours);
        }

        [Fact]
        public void RefreshIntervalHours_allows_the_minimum_value_of_1()
        {
            TfaSettingsStore store = NewStore();
            store.RefreshIntervalHours = 1;
            Assert.Equal(1, store.RefreshIntervalHours);
        }

        [Fact]
        public void RefreshIntervalHours_persists_via_the_documented_CustomConfig_key()
        {
            FakePluginHost host = new FakePluginHost();
            TfaSettingsStore store = new TfaSettingsStore(host);

            store.RefreshIntervalHours = 48;

            Assert.Equal(48L, host.CustomConfig.GetLong("KP2FAChecker.RefreshIntervalHours", -1));
        }

        // --- VerifyPgpSignature ---------------------------------------------------------------------

        [Fact]
        public void VerifyPgpSignature_defaults_to_true_when_never_set()
        {
            TfaSettingsStore store = NewStore();
            Assert.True(store.VerifyPgpSignature);
        }

        [Fact]
        public void VerifyPgpSignature_round_trips_false()
        {
            TfaSettingsStore store = NewStore();
            store.VerifyPgpSignature = false;
            Assert.False(store.VerifyPgpSignature);
        }

        [Fact]
        public void VerifyPgpSignature_round_trips_true_after_being_set_false()
        {
            TfaSettingsStore store = NewStore();
            store.VerifyPgpSignature = false;
            store.VerifyPgpSignature = true;
            Assert.True(store.VerifyPgpSignature);
        }

        [Fact]
        public void VerifyPgpSignature_persists_via_the_documented_CustomConfig_key()
        {
            FakePluginHost host = new FakePluginHost();
            TfaSettingsStore store = new TfaSettingsStore(host);

            store.VerifyPgpSignature = false;

            Assert.False(host.CustomConfig.GetBool("KP2FAChecker.VerifyPgpSignature", true));
        }

        // --- cross-setting isolation ----------------------------------------------------------------

        [Fact]
        public void Settings_are_independent_of_each_other()
        {
            TfaSettingsStore store = NewStore();

            store.Scope = TfaDataScope.SmsOnly;
            store.RefreshIntervalHours = 12;
            store.VerifyPgpSignature = false;

            Assert.Equal(TfaDataScope.SmsOnly, store.Scope);
            Assert.Equal(12, store.RefreshIntervalHours);
            Assert.False(store.VerifyPgpSignature);
        }

        // --- helpers ---------------------------------------------------------------------------------

        private static TfaSettingsStore NewStore()
        {
            return new TfaSettingsStore(new FakePluginHost());
        }
    }
}
