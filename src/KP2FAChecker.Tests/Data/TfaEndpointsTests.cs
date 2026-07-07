using System;
using System.Collections.Generic;
using System.Linq;
using KP2FAChecker.Data;
using Xunit;

namespace KP2FAChecker.Tests.Data
{
    /// <summary>
    /// Full public-surface coverage for <see cref="TfaEndpoints"/> — ported 1:1 from
    /// tools\SelfCheck\SelfCheck.cs, CheckScopeEndpointMapping / CheckSignedCacheKeyDistinctness.
    /// Covers <see cref="TfaEndpoints.ForScope"/> for every
    /// <see cref="TfaDataScope"/> member, the ".sig" variant via
    /// <see cref="TfaEndpoints.SignatureForScope"/>, and cache-key generation
    /// (<see cref="TfaEndpoints.CacheKey"/> / <see cref="TfaEndpoints.SignedCacheKey"/>) including
    /// distinctness between the plain and signed keys across all scopes.
    /// </summary>
    public class TfaEndpointsTests
    {
        [Theory]
        [InlineData(TfaDataScope.TotpOnly, "totp.json")]
        [InlineData(TfaDataScope.U2fOnly, "u2f.json")]
        [InlineData(TfaDataScope.SmsOnly, "sms.json")]
        [InlineData(TfaDataScope.EmailOnly, "email.json")]
        [InlineData(TfaDataScope.AnySupport, "all.json")]
        public void ForScope_maps_each_scope_to_its_endpoint_file(TfaDataScope scope, string expectedFile)
        {
            string url = TfaEndpoints.ForScope(scope);

            Assert.EndsWith("/" + expectedFile, url, StringComparison.Ordinal);
            Assert.StartsWith("https://api.2fa.directory/v4/", url, StringComparison.Ordinal);
        }

        [Fact]
        public void ForScope_unrecognised_enum_value_falls_back_to_all_json()
        {
            // default-branch coverage: any value outside the declared enum members hits the
            // "default" case in the switch, same as AnySupport.
            var outOfRange = (TfaDataScope)999;

            Assert.EndsWith("/all.json", TfaEndpoints.ForScope(outOfRange), StringComparison.Ordinal);
        }

        [Theory]
        [InlineData(TfaDataScope.TotpOnly)]
        [InlineData(TfaDataScope.U2fOnly)]
        [InlineData(TfaDataScope.SmsOnly)]
        [InlineData(TfaDataScope.EmailOnly)]
        [InlineData(TfaDataScope.AnySupport)]
        public void SignatureForScope_appends_dot_sig_to_the_scope_endpoint(TfaDataScope scope)
        {
            string expected = TfaEndpoints.ForScope(scope) + ".sig";

            Assert.Equal(expected, TfaEndpoints.SignatureForScope(scope));
        }

        [Theory]
        [InlineData(TfaDataScope.TotpOnly)]
        [InlineData(TfaDataScope.U2fOnly)]
        [InlineData(TfaDataScope.SmsOnly)]
        [InlineData(TfaDataScope.EmailOnly)]
        [InlineData(TfaDataScope.AnySupport)]
        public void CacheKey_is_prefixed_with_tfa_and_the_scope_name(TfaDataScope scope)
        {
            Assert.Equal("tfa_" + scope, TfaEndpoints.CacheKey(scope));
        }

        [Theory]
        [InlineData(TfaDataScope.TotpOnly)]
        [InlineData(TfaDataScope.U2fOnly)]
        [InlineData(TfaDataScope.SmsOnly)]
        [InlineData(TfaDataScope.EmailOnly)]
        [InlineData(TfaDataScope.AnySupport)]
        public void SignedCacheKey_is_prefixed_with_tfa_scope_name_and_signed_suffix(TfaDataScope scope)
        {
            Assert.Equal("tfa_" + scope + "_signed", TfaEndpoints.SignedCacheKey(scope));
        }

        [Theory]
        [InlineData(TfaDataScope.TotpOnly)]
        [InlineData(TfaDataScope.U2fOnly)]
        [InlineData(TfaDataScope.SmsOnly)]
        [InlineData(TfaDataScope.EmailOnly)]
        [InlineData(TfaDataScope.AnySupport)]
        public void CacheKey_and_SignedCacheKey_are_distinct_for_every_scope(TfaDataScope scope)
        {
            string plain = TfaEndpoints.CacheKey(scope);
            string signed = TfaEndpoints.SignedCacheKey(scope);

            Assert.NotEqual(plain, signed);
            Assert.EndsWith("_signed", signed, StringComparison.Ordinal);
            Assert.False(plain.EndsWith("_signed", StringComparison.Ordinal),
                "The plain cache key must never carry the _signed suffix for scope " + scope + ".");
        }

        [Fact]
        public void All_scope_cache_keys_are_pairwise_distinct()
        {
            // Toggling VerifyPgpSignature must never let one scope's cached payload collide with
            // another scope's (verified or unverified) cached payload.
            var allScopes = ((TfaDataScope[])Enum.GetValues(typeof(TfaDataScope))).ToList();

            var keys = new List<string>();
            foreach (TfaDataScope scope in allScopes)
            {
                keys.Add(TfaEndpoints.CacheKey(scope));
                keys.Add(TfaEndpoints.SignedCacheKey(scope));
            }

            Assert.Equal(keys.Count, keys.Distinct().Count());
        }
    }
}
