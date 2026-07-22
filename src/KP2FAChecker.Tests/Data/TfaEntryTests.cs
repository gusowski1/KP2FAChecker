using System.Collections.Generic;
using KP2FAChecker.Data;
using Xunit;

namespace KP2FAChecker.Tests.Data
{
    /// <summary>
    /// Full public-surface coverage for the <see cref="TfaEntry"/> DTO. Covers the parameterless
    /// constructor's defaults (never-null collections, empty
    /// domain), settable-property round-tripping, and the <see cref="TfaEntry.SupportsAny"/> logic
    /// (true iff Methods is non-null and non-empty) independent of the production mapper.
    /// </summary>
    public class TfaEntryTests
    {
        [Fact]
        public void Default_constructor_sets_domain_to_empty_string()
        {
            var entry = new TfaEntry();

            Assert.Equal(string.Empty, entry.Domain);
        }

        [Fact]
        public void Default_constructor_sets_methods_to_an_empty_non_null_list()
        {
            var entry = new TfaEntry();

            Assert.NotNull(entry.Methods);
            Assert.Empty(entry.Methods);
        }

        [Fact]
        public void Default_constructor_sets_custom_software_to_an_empty_non_null_list()
        {
            var entry = new TfaEntry();

            Assert.NotNull(entry.CustomSoftware);
            Assert.Empty(entry.CustomSoftware);
        }

        [Fact]
        public void Default_constructor_sets_custom_hardware_to_an_empty_non_null_list()
        {
            var entry = new TfaEntry();

            Assert.NotNull(entry.CustomHardware);
            Assert.Empty(entry.CustomHardware);
        }

        [Fact]
        public void Default_constructor_leaves_url_and_notes_fields_null()
        {
            var entry = new TfaEntry();

            Assert.Null(entry.DocumentationUrl);
            Assert.Null(entry.RecoveryUrl);
            Assert.Null(entry.Notes);
        }

        [Fact]
        public void Default_constructor_SupportsAny_is_false()
        {
            var entry = new TfaEntry();

            Assert.False(entry.SupportsAny);
        }

        [Fact]
        public void SupportsAny_is_true_when_methods_list_is_non_empty()
        {
            var entry = new TfaEntry { Methods = new[] { TfaMethod.Totp } };

            Assert.True(entry.SupportsAny);
        }

        [Fact]
        public void SupportsAny_is_false_when_methods_list_is_explicitly_empty()
        {
            var entry = new TfaEntry { Methods = new TfaMethod[0] };

            Assert.False(entry.SupportsAny);
        }

        [Fact]
        public void SupportsAny_is_false_when_methods_is_null()
        {
            var entry = new TfaEntry { Methods = null };

            Assert.False(entry.SupportsAny);
        }

        [Fact]
        public void Properties_round_trip_the_assigned_values()
        {
            var methods = new List<TfaMethod> { TfaMethod.Totp, TfaMethod.U2f };
            var software = new List<string> { "Duo" };
            var hardware = new List<string> { "YubiKey" };

            var entry = new TfaEntry
            {
                Domain = "example.com",
                Methods = methods,
                CustomSoftware = software,
                CustomHardware = hardware,
                DocumentationUrl = "https://example.com/docs",
                RecoveryUrl = "https://example.com/recovery",
                Notes = "note text"
            };

            Assert.Equal("example.com", entry.Domain);
            Assert.Same(methods, entry.Methods);
            Assert.Same(software, entry.CustomSoftware);
            Assert.Same(hardware, entry.CustomHardware);
            Assert.Equal("https://example.com/docs", entry.DocumentationUrl);
            Assert.Equal("https://example.com/recovery", entry.RecoveryUrl);
            Assert.Equal("note text", entry.Notes);
        }
    }
}
