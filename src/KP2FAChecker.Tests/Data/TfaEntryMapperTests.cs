using System.Collections;
using System.Collections.Generic;
using KP2FAChecker.Data;
using Xunit;

namespace KP2FAChecker.Tests.Data
{
    /// <summary>
    /// Full public-surface coverage for <see cref="TfaEntryMapper"/> — ported 1:1 from
    /// tools\SelfCheck\SelfCheck.cs, CheckMethodTokenParsing / CheckSkipDisabledRule. Covers
    /// <see cref="TfaEntryMapper.Map"/>: method-token parsing via the
    /// "methods" array (drop-unknown, de-duplicate, order-preserving), custom-software /
    /// custom-hardware product-name lists, documentation/recovery/notes presence and absence, and
    /// the "missing/empty methods -&gt; SupportsAny == false" skip-disabled rule (v4 schema — no
    /// contact/regions/additional-domains, those are v3-only and out of scope here).
    /// </summary>
    public class TfaEntryMapperTests
    {
        [Fact]
        public void Map_sets_the_domain_verbatim()
        {
            TfaEntry entry = Map("example.com", new Dictionary<string, object>());

            Assert.Equal("example.com", entry.Domain);
        }

        [Fact]
        public void Map_parses_recognised_method_tokens_in_order()
        {
            TfaEntry entry = Map("example.com", Methods("totp", "u2f", "sms"));

            Assert.Equal(
                new[] { TfaMethod.Totp, TfaMethod.U2f, TfaMethod.Sms },
                entry.Methods);
        }

        [Fact]
        public void Map_drops_unknown_tokens_forward_compat()
        {
            TfaEntry entry = Map("example.com", Methods("totp", "carrier-pigeon", "u2f"));

            Assert.DoesNotContain(TfaMethod.Unknown, entry.Methods);
            Assert.Equal(2, entry.Methods.Count);
        }

        [Fact]
        public void Map_deduplicates_repeated_tokens()
        {
            TfaEntry entry = Map("example.com", Methods("totp", "carrier-pigeon", "u2f", "totp"));

            Assert.Equal(2, entry.Methods.Count);
            Assert.Contains(TfaMethod.Totp, entry.Methods);
            Assert.Contains(TfaMethod.U2f, entry.Methods);
        }

        [Fact]
        public void Map_missing_methods_key_yields_SupportsAny_false()
        {
            TfaEntry entry = Map("disabled.com", new Dictionary<string, object>());

            Assert.False(entry.SupportsAny);
            Assert.Empty(entry.Methods);
        }

        [Fact]
        public void Map_empty_methods_array_yields_SupportsAny_false()
        {
            TfaEntry entry = Map("disabled.com", Methods());

            Assert.False(entry.SupportsAny);
        }

        [Fact]
        public void Map_only_unknown_tokens_yields_SupportsAny_false()
        {
            TfaEntry entry = Map("disabled.com", Methods("carrier-pigeon"));

            Assert.False(entry.SupportsAny);
        }

        [Fact]
        public void Map_recognised_token_yields_SupportsAny_true()
        {
            TfaEntry entry = Map("example.com", Methods("totp"));

            Assert.True(entry.SupportsAny);
        }

        [Fact]
        public void Map_reads_custom_software_product_names()
        {
            var data = Methods("custom-software");
            data["custom-software"] = ArrayOf("Duo", "Authy");

            TfaEntry entry = Map("example.com", data);

            Assert.Equal(new[] { "Duo", "Authy" }, entry.CustomSoftware);
        }

        [Fact]
        public void Map_reads_custom_hardware_product_names()
        {
            var data = Methods("custom-hardware");
            data["custom-hardware"] = ArrayOf("YubiKey");

            TfaEntry entry = Map("example.com", data);

            Assert.Equal(new[] { "YubiKey" }, entry.CustomHardware);
        }

        [Fact]
        public void Map_missing_custom_software_key_yields_empty_list()
        {
            TfaEntry entry = Map("example.com", Methods("totp"));

            Assert.Empty(entry.CustomSoftware);
        }

        [Fact]
        public void Map_missing_custom_hardware_key_yields_empty_list()
        {
            TfaEntry entry = Map("example.com", Methods("totp"));

            Assert.Empty(entry.CustomHardware);
        }

        [Fact]
        public void Map_product_name_list_wrong_type_yields_empty_list()
        {
            // GetStringList defensively returns an empty list when the value isn't an ArrayList
            // (e.g. a malformed/hostile payload) rather than throwing.
            var data = Methods("custom-software");
            data["custom-software"] = "not-a-list";

            TfaEntry entry = Map("example.com", data);

            Assert.Empty(entry.CustomSoftware);
        }

        [Fact]
        public void Map_product_name_list_skips_null_or_empty_entries()
        {
            var data = Methods("custom-software");
            var list = new ArrayList { "Duo", null, string.Empty, "Authy" };
            data["custom-software"] = list;

            TfaEntry entry = Map("example.com", data);

            Assert.Equal(new[] { "Duo", "Authy" }, entry.CustomSoftware);
        }

        [Fact]
        public void Map_reads_documentation_recovery_and_notes_when_present()
        {
            var data = Methods("totp");
            data["documentation"] = "https://example.com/2fa-docs";
            data["recovery"] = "https://example.com/2fa-recovery";
            data["notes"] = "Some free-text note.";

            TfaEntry entry = Map("example.com", data);

            Assert.Equal("https://example.com/2fa-docs", entry.DocumentationUrl);
            Assert.Equal("https://example.com/2fa-recovery", entry.RecoveryUrl);
            Assert.Equal("Some free-text note.", entry.Notes);
        }

        [Fact]
        public void Map_documentation_recovery_and_notes_absent_yield_null()
        {
            TfaEntry entry = Map("example.com", Methods("totp"));

            Assert.Null(entry.DocumentationUrl);
            Assert.Null(entry.RecoveryUrl);
            Assert.Null(entry.Notes);
        }

        [Fact]
        public void Map_string_field_wrong_type_yields_null_not_a_throw()
        {
            var data = Methods("totp");
            data["notes"] = 12345; // not a string

            TfaEntry entry = Map("example.com", data);

            Assert.Null(entry.Notes);
        }

        // --- helpers (mirrors tools\SelfCheck\SelfCheck.cs Map(...)/Methods(...)/ArrayOf(...)) ----

        private static TfaEntry Map(string domain, Dictionary<string, object> data)
        {
            return TfaEntryMapper.Map(domain, data);
        }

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
    }
}
