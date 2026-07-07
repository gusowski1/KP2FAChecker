using System.Collections;
using System.Collections.Generic;
using KP2FAChecker.Data;
using KP2FAChecker.UI;
using KeeRadar.Shared.KeePassUi;
using Xunit;

namespace KP2FAChecker.Tests.UI
{
    /// <summary>
    /// Full public-surface coverage of <see cref="TfaDetailModelBuilder"/> — <c>Build</c> and
    /// <c>BuildMethodsText</c>, not just one touched member. <c>TfaDetailModelBuilder</c> is
    /// <c>internal</c>; visible here via the
    /// existing <c>InternalsVisibleTo("KP2FAChecker.Tests")</c>.
    /// </summary>
    public class TfaDetailModelBuilderTests
    {
        // --- Build: banner / attribution / domain -------------------------------------------------

        [Fact]
        public void Build_always_sets_domain_banner_title_and_attribution()
        {
            EntryDetailModel model = TfaDetailModelBuilder.Build("example.com", null);

            Assert.Equal("example.com", model.Domain);
            Assert.Equal("2FA Details", model.BannerTitle);
            Assert.Equal(
                "Data sourced from 2FA Directory by 2factorauth. (MIT)",
                model.Attribution);
        }

        [Fact]
        public void Build_with_null_entry_leaves_EmptyMessage_null_so_the_form_shows_its_default()
        {
            EntryDetailModel model = TfaDetailModelBuilder.Build("example.com", null);
            Assert.Null(model.EmptyMessage);
        }

        [Fact]
        public void Build_with_null_entry_produces_no_rows()
        {
            EntryDetailModel model = TfaDetailModelBuilder.Build("example.com", null);
            Assert.Empty(model.Rows);
        }

        [Fact]
        public void Build_with_an_entry_with_no_fields_set_produces_no_rows()
        {
            TfaEntry entry = new TfaEntry();
            EntryDetailModel model = TfaDetailModelBuilder.Build("example.com", entry);
            Assert.Empty(model.Rows);
        }

        // --- Build: row presence per field ---------------------------------------------------------

        [Fact]
        public void Build_adds_a_methods_row_only_when_methods_text_is_non_empty()
        {
            TfaEntry entry = Map(Methods("totp"));

            EntryDetailModel model = TfaDetailModelBuilder.Build("example.com", entry);

            TextDetailRow row = Assert.IsType<TextDetailRow>(Assert.Single(model.Rows));
            Assert.Equal("2FA methods", row.Label);
            Assert.Equal("TOTP", row.Value);
        }

        [Fact]
        public void Build_omits_the_methods_row_when_there_are_no_recognised_methods()
        {
            TfaEntry entry = Map(new Dictionary<string, object>());

            EntryDetailModel model = TfaDetailModelBuilder.Build("example.com", entry);

            Assert.Empty(model.Rows);
        }

        [Fact]
        public void Build_adds_a_documentation_link_row_only_when_the_url_is_present()
        {
            TfaEntry entry = new TfaEntry { DocumentationUrl = "https://example.com/docs" };

            EntryDetailModel model = TfaDetailModelBuilder.Build("example.com", entry);

            LinkDetailRow row = Assert.IsType<LinkDetailRow>(Assert.Single(model.Rows));
            Assert.Equal("Documentation", row.Label);
            Assert.Equal("https://example.com/docs", row.Url);
        }

        [Fact]
        public void Build_adds_a_recovery_link_row_only_when_the_url_is_present()
        {
            TfaEntry entry = new TfaEntry { RecoveryUrl = "https://example.com/recover" };

            EntryDetailModel model = TfaDetailModelBuilder.Build("example.com", entry);

            LinkDetailRow row = Assert.IsType<LinkDetailRow>(Assert.Single(model.Rows));
            Assert.Equal("Recovery", row.Label);
            Assert.Equal("https://example.com/recover", row.Url);
        }

        [Fact]
        public void Build_adds_a_notes_row_only_when_notes_are_present()
        {
            TfaEntry entry = new TfaEntry { Notes = "Some notes." };

            EntryDetailModel model = TfaDetailModelBuilder.Build("example.com", entry);

            NotesDetailRow row = Assert.IsType<NotesDetailRow>(Assert.Single(model.Rows));
            Assert.Equal("Notes", row.Label);
            Assert.Equal("Some notes.", row.Text);
        }

        [Fact]
        public void Build_orders_rows_methods_documentation_recovery_notes()
        {
            TfaEntry entry = Map(Methods("totp"));
            entry.DocumentationUrl = "https://example.com/docs";
            entry.RecoveryUrl = "https://example.com/recover";
            entry.Notes = "note";

            EntryDetailModel model = TfaDetailModelBuilder.Build("example.com", entry);

            IList<EntryDetailRow> rows = model.Rows;
            Assert.Equal(4, rows.Count);
            Assert.Equal("2FA methods", rows[0].Label);
            Assert.Equal("Documentation", rows[1].Label);
            Assert.Equal("Recovery", rows[2].Label);
            Assert.Equal("Notes", rows[3].Label);
        }

        // --- BuildMethodsText -----------------------------------------------------------------------

        [Fact]
        public void BuildMethodsText_null_entry_yields_empty_string()
        {
            Assert.Equal(string.Empty, TfaDetailModelBuilder.BuildMethodsText(null));
        }

        [Fact]
        public void BuildMethodsText_entry_with_null_Methods_yields_empty_string()
        {
            TfaEntry entry = new TfaEntry { Methods = null };
            Assert.Equal(string.Empty, TfaDetailModelBuilder.BuildMethodsText(entry));
        }

        [Fact]
        public void BuildMethodsText_orders_methods_by_security_priority_not_input_order()
        {
            // Input order is u2f, totp — DisplayOrder puts Totp before U2f.
            TfaEntry entry = Map(Methods("u2f", "totp"));

            Assert.Equal("TOTP, Security Key", TfaDetailModelBuilder.BuildMethodsText(entry));
        }

        [Fact]
        public void BuildMethodsText_joins_all_standard_methods_in_priority_order()
        {
            TfaEntry entry = Map(Methods("call", "sms", "email", "u2f", "totp"));

            Assert.Equal(
                "TOTP, Security Key, Email, SMS, Phone Call",
                TfaDetailModelBuilder.BuildMethodsText(entry));
        }

        [Fact]
        public void BuildMethodsText_custom_software_is_omitted_when_the_product_list_is_empty()
        {
            TfaEntry entry = Map(Methods("totp", "custom-software"));
            // custom-software token present, but no product names supplied.
            entry.CustomSoftware = new string[0];

            Assert.Equal("TOTP", TfaDetailModelBuilder.BuildMethodsText(entry));
        }

        [Fact]
        public void BuildMethodsText_custom_software_appends_product_names_when_present()
        {
            Dictionary<string, object> data = Methods("totp", "custom-software");
            data["custom-software"] = ArrayOf("Duo", "Authy");
            TfaEntry entry = Map(data);

            Assert.Equal("TOTP, Software (Duo, Authy)", TfaDetailModelBuilder.BuildMethodsText(entry));
        }

        [Fact]
        public void BuildMethodsText_custom_hardware_is_omitted_when_the_product_list_is_empty()
        {
            TfaEntry entry = Map(Methods("totp", "custom-hardware"));
            entry.CustomHardware = new string[0];

            Assert.Equal("TOTP", TfaDetailModelBuilder.BuildMethodsText(entry));
        }

        [Fact]
        public void BuildMethodsText_custom_hardware_appends_product_names_when_present()
        {
            Dictionary<string, object> data = Methods("totp", "custom-hardware");
            data["custom-hardware"] = ArrayOf("YubiKey");
            TfaEntry entry = Map(data);

            Assert.Equal("TOTP, Hardware (YubiKey)", TfaDetailModelBuilder.BuildMethodsText(entry));
        }

        [Fact]
        public void BuildMethodsText_both_custom_kinds_appear_after_standard_methods()
        {
            Dictionary<string, object> data = Methods("totp", "custom-software", "custom-hardware");
            data["custom-software"] = ArrayOf("Duo");
            data["custom-hardware"] = ArrayOf("YubiKey");
            TfaEntry entry = Map(data);

            Assert.Equal(
                "TOTP, Software (Duo), Hardware (YubiKey)",
                TfaDetailModelBuilder.BuildMethodsText(entry));
        }

        [Fact]
        public void BuildMethodsText_no_methods_yields_empty_string()
        {
            TfaEntry entry = Map(new Dictionary<string, object>());
            Assert.Equal(string.Empty, TfaDetailModelBuilder.BuildMethodsText(entry));
        }

        // --- helpers -----------------------------------------------------------------------------

        private static TfaEntry Map(Dictionary<string, object> data)
        {
            return TfaEntryMapper.Map("example.com", data);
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
