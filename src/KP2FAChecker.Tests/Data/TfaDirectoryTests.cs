using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KP2FAChecker.Data;
using Xunit;

namespace KP2FAChecker.Tests.Data
{
    /// <summary>
    /// Full public-surface coverage of <see cref="TfaDirectory"/>, covering the full logic
    /// surface, not just one touched member. <c>Build</c> is <c>internal</c> so it is
    /// invoked here via reflection (mirrors production usage from
    /// <see cref="TfaDirectoryService"/>, which is in the same assembly). Unlike the
    /// KPPasskeyChecker mirror (<c>PasskeyDirectory</c>), the v4 API has no
    /// <c>additional-domains</c> alias expansion — each alias is its own top-level key — and
    /// <c>Build</c> additionally skips any entry whose <c>SupportsAny</c> is false (v4's
    /// disabled-site / empty-object / no-methods convention). Covers construction via
    /// <c>Build</c>, domain lookup (case-insensitivity, absent/null/empty lookups), the
    /// skip-disabled rule, and the <c>Count</c> aggregate.
    /// </summary>
    public class TfaDirectoryTests
    {
        [Fact]
        public void Build_with_empty_raw_data_yields_a_directory_with_Count_zero()
        {
            TfaDirectory directory = Build(new Dictionary<string, object>());
            Assert.Equal(0, directory.Count);
        }

        [Fact]
        public void Build_indexes_one_entry_per_top_level_domain_key()
        {
            var raw = new Dictionary<string, object>
            {
                { "example.com", Methods("totp") },
                { "example.org", Methods("u2f") },
            };

            TfaDirectory directory = Build(raw);

            Assert.Equal(2, directory.Count);
        }

        [Fact]
        public void FindByDomain_returns_the_matching_entry()
        {
            var raw = new Dictionary<string, object> { { "example.com", Methods("totp") } };
            TfaDirectory directory = Build(raw);

            TfaEntry entry = directory.FindByDomain("example.com");

            Assert.NotNull(entry);
            Assert.Equal("example.com", entry.Domain);
        }

        [Fact]
        public void FindByDomain_lookup_is_case_insensitive()
        {
            var raw = new Dictionary<string, object> { { "Example.com", Methods("totp") } };
            TfaDirectory directory = Build(raw);

            Assert.NotNull(directory.FindByDomain("EXAMPLE.COM"));
            Assert.NotNull(directory.FindByDomain("example.com"));
        }

        [Fact]
        public void FindByDomain_unknown_domain_returns_null()
        {
            TfaDirectory directory = Build(new Dictionary<string, object>());
            Assert.Null(directory.FindByDomain("unknown.example"));
        }

        [Fact]
        public void FindByDomain_null_domain_returns_null_without_throwing()
        {
            TfaDirectory directory = Build(new Dictionary<string, object>());
            Assert.Null(directory.FindByDomain(null));
        }

        [Fact]
        public void FindByDomain_empty_domain_returns_null_without_throwing()
        {
            TfaDirectory directory = Build(new Dictionary<string, object>());
            Assert.Null(directory.FindByDomain(string.Empty));
        }

        [Fact]
        public void Build_skips_entries_with_no_methods_array_disabled_site_convention()
        {
            // v4 marks disabled sites with an empty object ("domain": {}).
            var raw = new Dictionary<string, object>
            {
                { "disabled.example", new Dictionary<string, object>() },
            };

            TfaDirectory directory = Build(raw);

            Assert.Equal(0, directory.Count);
            Assert.Null(directory.FindByDomain("disabled.example"));
        }

        [Fact]
        public void Build_skips_entries_whose_methods_array_is_empty()
        {
            var raw = new Dictionary<string, object> { { "empty.example", Methods() } };

            TfaDirectory directory = Build(raw);

            Assert.Equal(0, directory.Count);
        }

        [Fact]
        public void Build_skips_entries_whose_only_methods_are_unrecognised_tokens()
        {
            // All tokens drop to TfaMethod.Unknown, so Methods.Count == 0 -> SupportsAny == false.
            var raw = new Dictionary<string, object> { { "future.example", Methods("carrier-pigeon") } };

            TfaDirectory directory = Build(raw);

            Assert.Equal(0, directory.Count);
        }

        [Fact]
        public void Build_indexes_entries_that_do_support_at_least_one_method()
        {
            var raw = new Dictionary<string, object>
            {
                { "supported.example", Methods("totp") },
                { "disabled.example", new Dictionary<string, object>() },
            };

            TfaDirectory directory = Build(raw);

            Assert.Equal(1, directory.Count);
            Assert.NotNull(directory.FindByDomain("supported.example"));
            Assert.Null(directory.FindByDomain("disabled.example"));
        }

        [Fact]
        public void Build_skips_top_level_entries_whose_value_is_not_an_object()
        {
            var raw = new Dictionary<string, object>
            {
                { "example.com", Methods("totp") },
                { "malformed.example", "not-an-object" },
                { "also-malformed.example", 42 },
            };

            TfaDirectory directory = Build(raw);

            Assert.Equal(1, directory.Count);
            Assert.Null(directory.FindByDomain("malformed.example"));
            Assert.Null(directory.FindByDomain("also-malformed.example"));
        }

        [Fact]
        public void Build_does_not_expand_additional_domains_v4_has_no_alias_field()
        {
            // v4 does NOT expose "additional-domains" — even if present in the raw payload, no
            // alias expansion happens (unlike PasskeyDirectory). Each domain is its own key.
            var data = Methods("totp");
            data["additional-domains"] = MakeArrayList("example.net");
            var raw = new Dictionary<string, object> { { "example.com", data } };

            TfaDirectory directory = Build(raw);

            Assert.Equal(1, directory.Count);
            Assert.NotNull(directory.FindByDomain("example.com"));
            Assert.Null(directory.FindByDomain("example.net"));
        }

        // --- helpers -----------------------------------------------------------------------------

        private static TfaDirectory Build(Dictionary<string, object> raw)
        {
            MethodInfo method = typeof(TfaDirectory).GetMethod(
                "Build", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(method); // fails loudly if the internal signature ever changes
            return (TfaDirectory)method.Invoke(null, new object[] { raw });
        }

        private static Dictionary<string, object> Methods(params string[] tokens)
        {
            return new Dictionary<string, object> { { "methods", MakeArrayList(tokens) } };
        }

        private static ArrayList MakeArrayList(params string[] items)
        {
            var list = new ArrayList();
            foreach (string item in items)
                list.Add(item);
            return list;
        }
    }
}
