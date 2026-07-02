using System.Collections;
using System.Collections.Generic;
using KeePassLib;
using KeePassLib.Security;
using KP2FAChecker.Data;
using KP2FAChecker.UI;
using Xunit;

namespace KP2FAChecker.Tests.UI
{
    /// <summary>
    /// Tests for the entry-list cell formatting (logic changed in v0.5.0 — the "[Active]" bracket
    /// form is now used consistently whether or not the domain is in the directory).
    ///
    /// Full public-(logic-)surface coverage per the F-O DoD addendum (CLAUDE.local.md,
    /// "Definition of Done — Zusatz", mirrors P-O): ComposeCellValue, FormatEntry, HasStoredOtp
    /// and SupportsCellAction are the logic-bearing members of TfaColumnProvider; all are covered
    /// here. ComposeCellValue/FormatEntry/HasStoredOtp are ported 1:1 from
    /// tools\SelfCheck\SelfCheck.cs (CheckFormatEntry / CheckStoredOtpState).
    /// </summary>
    public class TfaColumnProviderTests
    {
        [Fact]
        public void SupportsCellAction_column_name_returns_true()
        {
            TfaColumnProvider provider = new TfaColumnProvider(null);
            Assert.True(provider.SupportsCellAction(TfaColumnProvider.ColumnName));
        }

        [Fact]
        public void SupportsCellAction_other_column_name_returns_false()
        {
            TfaColumnProvider provider = new TfaColumnProvider(null);
            Assert.False(provider.SupportsCellAction("Some Other Column"));
        }

        [Fact]
        public void SupportsCellAction_null_returns_false()
        {
            TfaColumnProvider provider = new TfaColumnProvider(null);
            Assert.False(provider.SupportsCellAction(null));
        }

        [Theory]
        [InlineData("TOTP, Security Key", true, "[Active] TOTP, Security Key")]
        [InlineData("TOTP, Security Key", false, "[Inactive] TOTP, Security Key")]
        [InlineData("", true, "[Active]")]
        [InlineData("", false, "")]
        [InlineData(null, true, "[Active]")]
        [InlineData(null, false, "")]
        public void ComposeCellValue_formats_status_prefix(
            string directoryValue, bool hasStoredOtp, string expected)
        {
            Assert.Equal(expected, TfaColumnProvider.ComposeCellValue(directoryValue, hasStoredOtp));
        }

        [Fact]
        public void FormatEntry_totp_u2f_sms_yields_joined_labels()
        {
            TfaEntry entry = Map("example.com", Methods("totp", "u2f", "sms"));
            Assert.Equal("TOTP, Security Key, SMS", TfaColumnProvider.FormatEntry(entry));
        }

        [Fact]
        public void FormatEntry_custom_software_appends_product_names()
        {
            Dictionary<string, object> data = Methods("totp", "u2f", "custom-software");
            data["custom-software"] = ArrayOf("Duo");
            TfaEntry entry = Map("example.com", data);

            Assert.Equal("TOTP, Security Key, Software (Duo)", TfaColumnProvider.FormatEntry(entry));
        }

        [Fact]
        public void FormatEntry_no_methods_yields_empty()
        {
            TfaEntry entry = Map("example.com", new Dictionary<string, object>());
            Assert.Equal(string.Empty, TfaColumnProvider.FormatEntry(entry));
        }

        [Fact]
        public void HasStoredOtp_no_fields_returns_false()
        {
            Assert.False(TfaColumnProvider.HasStoredOtp(EntryWith()));
        }

        [Fact]
        public void HasStoredOtp_timeotp_secret_field_returns_true()
        {
            Assert.True(TfaColumnProvider.HasStoredOtp(EntryWith("TimeOtp-Secret")));
        }

        [Fact]
        public void HasStoredOtp_hmacotp_secret_field_returns_true()
        {
            Assert.True(TfaColumnProvider.HasStoredOtp(EntryWith("HmacOtp-Secret")));
        }

        [Fact]
        public void HasStoredOtp_both_otp_types_return_true()
        {
            Assert.True(TfaColumnProvider.HasStoredOtp(
                EntryWith("HmacOtp-Secret", "TimeOtp-Secret", "TimeOtp-Period")));
        }

        [Fact]
        public void HasStoredOtp_lowercase_prefix_returns_true()
        {
            Assert.True(TfaColumnProvider.HasStoredOtp(EntryWith("timeotp-secret")));
        }

        [Fact]
        public void HasStoredOtp_unrelated_standard_fields_return_false()
        {
            Assert.False(TfaColumnProvider.HasStoredOtp(
                EntryWith(PwDefs.UserNameField, PwDefs.PasswordField, PwDefs.TitleField)));
        }

        // Mirrors tools\SelfCheck\SelfCheck.cs Map(...): delegates to the production mapper so the
        // constructed TfaEntry matches exactly what live directory JSON would produce.
        private static TfaEntry Map(string domain, Dictionary<string, object> data)
        {
            return TfaEntryMapper.Map(domain, data);
        }

        // Mirrors tools\SelfCheck\SelfCheck.cs Methods(...): builds a data dict with a "methods"
        // ArrayList (the shape the JSON deserialiser produces).
        private static Dictionary<string, object> Methods(params string[] tokens)
        {
            return new Dictionary<string, object> { { "methods", ArrayOf(tokens) } };
        }

        private static ArrayList ArrayOf(params string[] values)
        {
            var list = new ArrayList();
            foreach (string v in values) list.Add(v);
            return list;
        }

        // Mirrors tools\SelfCheck\SelfCheck.cs EntryWith(...): builds a PwEntry carrying the given
        // string-field names (values are irrelevant — HasStoredOtp only reads field names).
        private static PwEntry EntryWith(params string[] fieldNames)
        {
            PwEntry pe = new PwEntry(true, true);
            foreach (string name in fieldNames)
                pe.Strings.Set(name, new ProtectedString(false, "x"));
            return pe;
        }
    }
}
