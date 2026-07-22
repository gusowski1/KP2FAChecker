using System.Collections;
using System.Collections.Generic;
using System.Reflection;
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
    /// Full public-(logic-)surface coverage per the project's test-coverage Definition of Done
    /// (mirrors the equivalent KPPasskeyChecker addendum): ComposeCellValue, FormatEntry,
    /// HasStoredOtp and SupportsCellAction are the logic-bearing members of TfaColumnProvider;
    /// all are covered here. ComposeCellValue/FormatEntry/HasStoredOtp are ported 1:1 from
    /// tools\SelfCheck\SelfCheck.cs (CheckFormatEntry / CheckStoredOtpState).
    ///
    /// Additionally covered here (QA coverage pass, without live KeePass services — mirrors the
    /// equivalent KPPasskeyChecker addendum):
    /// <list type="bullet">
    /// <item><c>GetCellData</c> — the directory-unavailable branch. No test in this assembly ever
    /// calls <see cref="TfaDirectoryService.Initialize"/>, so
    /// <see cref="TfaDirectoryService.IsAvailable"/> is false for the whole run and
    /// <c>LookupDirectoryValue</c> short-circuits before ever reaching <c>ExtractHost</c> — this
    /// exercises the full public method deterministically, with no live HTTP/service dependency.
    /// The directory-available branch needs a live <see cref="TfaDirectoryService"/> (HTTP fetch +
    /// background timer, no injection seam — see its documented <c>TestCoverageExemptions.Entries</c>
    /// reason) and stays out of scope here.</item>
    /// <item><c>PerformCellAction</c> / <c>ShowDetailDialog</c> — only their early-return guard
    /// clauses (wrong column name, null entry). Reaching past the guard calls
    /// <c>EntryDetailForm.ShowDialog()</c> (a modal WinForms dialog), which cannot run headless in
    /// a unit test — deliberately not exercised here.</item>
    /// <item><c>ExtractHost</c> — a private, pure (KeePass-free logic, only reads
    /// <c>PwEntry.Strings</c>) URL-to-host parser, invoked via reflection (same established pattern
    /// as <c>TfaDirectoryTests.Build</c> for a non-public static member): missing/blank URL,
    /// scheme-less host, full URL, and a malformed URL that trips the internal catch.</item>
    /// <item><c>Lookup</c> — a private domain-candidate walk over a <see cref="TfaDirectory"/>,
    /// invoked via reflection together with the same <c>TfaDirectory.Build</c> reflection helper
    /// used by <c>TfaDirectoryTests</c>: direct match, subdomain-candidate match, and no match.</item>
    /// </list>
    /// </summary>
    public class TfaColumnProviderTests
    {
        [Fact]
        public void ColumnNames_returns_the_single_column_name()
        {
            TfaColumnProvider provider = new TfaColumnProvider(null);

            Assert.Equal(new[] { TfaColumnProvider.ColumnName }, provider.ColumnNames);
        }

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

        // directoryHasData = the directory was consultable for this entry and simply had no match
        // (case (a)). When hasStoredOtp is true the flag is irrelevant (stored always wins ->
        // "[Active]"). When directoryValue is non-empty the flag is likewise irrelevant (a directory
        // hit always wins). Only the fully-blank + not-stored combination distinguishes "[No Data]"
        // (case a: directory consulted, no hit) from "" (case b/c: not consultable / no URL). null
        // directoryValue is treated the same as empty, consistent with existing behaviour.
        [Theory]
        [InlineData("TOTP, Security Key", true, true, "[Active] TOTP, Security Key")]
        [InlineData("TOTP, Security Key", false, true, "[Inactive] TOTP, Security Key")]
        [InlineData("", true, true, "[Active]")]
        [InlineData("", true, false, "[Active]")]
        [InlineData("", false, true, "[No Data]")]
        [InlineData("", false, false, "")]
        [InlineData(null, false, false, "")]
        [InlineData(null, false, true, "[No Data]")]
        public void ComposeCellValue_formats_status_prefix(
            string directoryValue, bool hasStoredOtp, bool directoryHasData, string expected)
        {
            Assert.Equal(expected,
                TfaColumnProvider.ComposeCellValue(directoryValue, hasStoredOtp, directoryHasData));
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
        public void FormatEntry_custom_hardware_appends_product_names()
        {
            Dictionary<string, object> data = Methods("totp", "custom-hardware");
            data["custom-hardware"] = ArrayOf("YubiKey");
            TfaEntry entry = Map("example.com", data);

            Assert.Equal("TOTP, Hardware (YubiKey)", TfaColumnProvider.FormatEntry(entry));
        }

        [Fact]
        public void FormatEntry_no_methods_yields_empty()
        {
            TfaEntry entry = Map("example.com", new Dictionary<string, object>());
            Assert.Equal(string.Empty, TfaColumnProvider.FormatEntry(entry));
        }

        [Fact]
        public void HasStoredOtp_null_entry_returns_false()
        {
            Assert.False(TfaColumnProvider.HasStoredOtp(null));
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

        // ---- GetCellData: directory-unavailable branch (no live KeePass service needed) ---------

        [Fact]
        public void GetCellData_directory_unavailable_no_stored_otp_returns_empty()
        {
            Assert.False(
                TfaDirectoryService.IsAvailable,
                "Precondition: no test in this assembly calls TfaDirectoryService.Initialize, so "
                    + "GetCellData must take the directory-unavailable branch here.");

            TfaColumnProvider provider = new TfaColumnProvider(null);

            Assert.Equal(string.Empty, provider.GetCellData(TfaColumnProvider.ColumnName, EntryWith()));
        }

        [Fact]
        public void GetCellData_directory_unavailable_with_stored_otp_returns_active()
        {
            Assert.False(
                TfaDirectoryService.IsAvailable,
                "Precondition: no test in this assembly calls TfaDirectoryService.Initialize, so "
                    + "GetCellData must take the directory-unavailable branch here.");

            TfaColumnProvider provider = new TfaColumnProvider(null);

            Assert.Equal(
                "[Active]",
                provider.GetCellData(TfaColumnProvider.ColumnName, EntryWith("TimeOtp-Secret")));
        }

        // ---- PerformCellAction / ShowDetailDialog: guard clauses only ---------------------------
        // Reaching past these guards calls EntryDetailForm.ShowDialog() (a modal WinForms dialog),
        // which cannot run headless in a unit test — deliberately not exercised beyond the guard.

        [Fact]
        public void PerformCellAction_wrong_column_name_is_a_no_op()
        {
            TfaColumnProvider provider = new TfaColumnProvider(null);

            provider.PerformCellAction("Some Other Column", EntryWith());
        }

        [Fact]
        public void PerformCellAction_null_entry_is_a_no_op()
        {
            TfaColumnProvider provider = new TfaColumnProvider(null);

            provider.PerformCellAction(TfaColumnProvider.ColumnName, null);
        }

        [Fact]
        public void ShowDetailDialog_null_entry_is_a_no_op()
        {
            TfaColumnProvider provider = new TfaColumnProvider(null);

            provider.ShowDetailDialog(null);
        }

        // ---- ExtractHost: private, pure URL-to-host parser (reflection, same pattern as ---------
        // ---- TfaDirectoryTests.Build for a non-public static member) ----------------------------

        [Fact]
        public void ExtractHost_no_url_field_returns_null()
        {
            Assert.Null(ExtractHost(EntryWith()));
        }

        [Fact]
        public void ExtractHost_blank_url_returns_null()
        {
            PwEntry pe = new PwEntry(true, true);
            pe.Strings.Set(PwDefs.UrlField, new ProtectedString(false, "   "));

            Assert.Null(ExtractHost(pe));
        }

        [Fact]
        public void ExtractHost_scheme_less_host_gets_https_prefixed_and_parsed()
        {
            PwEntry pe = new PwEntry(true, true);
            pe.Strings.Set(PwDefs.UrlField, new ProtectedString(false, "example.com"));

            Assert.Equal("example.com", ExtractHost(pe));
        }

        [Fact]
        public void ExtractHost_full_url_with_scheme_returns_host()
        {
            PwEntry pe = new PwEntry(true, true);
            pe.Strings.Set(PwDefs.UrlField, new ProtectedString(false, "https://example.com/path?q=1"));

            Assert.Equal("example.com", ExtractHost(pe));
        }

        [Fact]
        public void ExtractHost_malformed_url_is_caught_and_returns_null()
        {
            // Already contains "://" (so no https:// prefix is applied) but has no host component
            // -> new Uri(...) throws UriFormatException, caught internally, returns null.
            PwEntry pe = new PwEntry(true, true);
            pe.Strings.Set(PwDefs.UrlField, new ProtectedString(false, "https://"));

            Assert.Null(ExtractHost(pe));
        }

        // ---- Lookup: private domain-candidate walk over a TfaDirectory (reflection) -------------

        [Fact]
        public void Lookup_direct_host_match_returns_entry()
        {
            TfaDirectory dir = BuildDirectory(RawWithDomain("example.com"));

            TfaEntry entry = Lookup(dir, "example.com");

            Assert.NotNull(entry);
            Assert.Equal("example.com", entry.Domain);
        }

        [Fact]
        public void Lookup_subdomain_walks_up_to_registrable_domain_match()
        {
            TfaDirectory dir = BuildDirectory(RawWithDomain("example.com"));

            TfaEntry entry = Lookup(dir, "mail.example.com");

            Assert.NotNull(entry);
            Assert.Equal("example.com", entry.Domain);
        }

        [Fact]
        public void Lookup_no_match_anywhere_returns_null()
        {
            TfaDirectory dir = BuildDirectory(RawWithDomain("example.com"));

            Assert.Null(Lookup(dir, "totally-different.example"));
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

        private static string ExtractHost(PwEntry pe)
        {
            MethodInfo method = typeof(TfaColumnProvider).GetMethod(
                "ExtractHost", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method); // fails loudly if the internal signature ever changes
            return (string)method.Invoke(null, new object[] { pe });
        }

        private static TfaEntry Lookup(TfaDirectory dir, string host)
        {
            MethodInfo method = typeof(TfaColumnProvider).GetMethod(
                "Lookup", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method); // fails loudly if the internal signature ever changes
            return (TfaEntry)method.Invoke(null, new object[] { dir, host });
        }

        // Mirrors TfaDirectoryTests.Build: TfaDirectory.Build is internal, invoked via reflection
        // (same signature/pattern already pinned there).
        private static TfaDirectory BuildDirectory(Dictionary<string, object> raw)
        {
            MethodInfo method = typeof(TfaDirectory).GetMethod(
                "Build", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method); // fails loudly if the internal signature ever changes
            return (TfaDirectory)method.Invoke(null, new object[] { raw });
        }

        private static Dictionary<string, object> RawWithDomain(string domain)
        {
            return new Dictionary<string, object>
            {
                { domain, Methods("totp") }
            };
        }
    }
}
