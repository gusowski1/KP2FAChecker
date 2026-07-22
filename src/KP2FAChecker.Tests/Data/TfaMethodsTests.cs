using KP2FAChecker.Data;
using Xunit;

namespace KP2FAChecker.Tests.Data
{
    /// <summary>
    /// Full public-surface coverage for <see cref="TfaMethods"/> — ported 1:1 from
    /// tools\SelfCheck\SelfCheck.cs, CheckMethodTokenParsing. Covers
    /// <see cref="TfaMethods.Parse"/> for every recognised v4 token (case-insensitively, with
    /// surrounding whitespace), the forward-compat "unknown token -> Unknown" fallback, null/empty
    /// input, and <see cref="TfaMethods.Label"/> for every <see cref="TfaMethod"/> enum member
    /// including the Unknown fallback label.
    /// </summary>
    public class TfaMethodsTests
    {
        [Theory]
        [InlineData("sms", TfaMethod.Sms)]
        [InlineData("call", TfaMethod.Call)]
        [InlineData("email", TfaMethod.Email)]
        [InlineData("totp", TfaMethod.Totp)]
        [InlineData("u2f", TfaMethod.U2f)]
        [InlineData("custom-software", TfaMethod.CustomSoftware)]
        [InlineData("custom-hardware", TfaMethod.CustomHardware)]
        public void Parse_recognised_token_maps_to_the_expected_method(string token, TfaMethod expected)
        {
            Assert.Equal(expected, TfaMethods.Parse(token));
        }

        [Theory]
        [InlineData("TOTP", TfaMethod.Totp)]
        [InlineData("ToTp", TfaMethod.Totp)]
        [InlineData("U2F", TfaMethod.U2f)]
        [InlineData("SMS", TfaMethod.Sms)]
        [InlineData("EMAIL", TfaMethod.Email)]
        [InlineData("CALL", TfaMethod.Call)]
        [InlineData("CUSTOM-SOFTWARE", TfaMethod.CustomSoftware)]
        [InlineData("CUSTOM-HARDWARE", TfaMethod.CustomHardware)]
        public void Parse_is_case_insensitive(string token, TfaMethod expected)
        {
            Assert.Equal(expected, TfaMethods.Parse(token));
        }

        [Theory]
        [InlineData(" totp ")]
        [InlineData("\ttotp\t")]
        [InlineData(" TOTP ")]
        public void Parse_trims_surrounding_whitespace(string token)
        {
            Assert.Equal(TfaMethod.Totp, TfaMethods.Parse(token));
        }

        [Theory]
        [InlineData("carrier-pigeon")]
        [InlineData("hotp")]
        [InlineData("push")]
        [InlineData("unknown-future-method")]
        public void Parse_unrecognised_token_is_forward_compatible_and_returns_Unknown(string token)
        {
            Assert.Equal(TfaMethod.Unknown, TfaMethods.Parse(token));
        }

        [Fact]
        public void Parse_null_returns_Unknown()
        {
            Assert.Equal(TfaMethod.Unknown, TfaMethods.Parse(null));
        }

        [Fact]
        public void Parse_empty_string_returns_Unknown()
        {
            Assert.Equal(TfaMethod.Unknown, TfaMethods.Parse(string.Empty));
        }

        [Theory]
        [InlineData(TfaMethod.Sms, "SMS")]
        [InlineData(TfaMethod.Call, "Phone Call")]
        [InlineData(TfaMethod.Email, "Email")]
        [InlineData(TfaMethod.Totp, "TOTP")]
        [InlineData(TfaMethod.U2f, "Security Key")]
        [InlineData(TfaMethod.CustomSoftware, "Software")]
        [InlineData(TfaMethod.CustomHardware, "Hardware")]
        public void Label_returns_the_expected_human_readable_text(TfaMethod method, string expected)
        {
            Assert.Equal(expected, TfaMethods.Label(method));
        }

        [Fact]
        public void Label_unknown_method_returns_empty_string()
        {
            Assert.Equal(string.Empty, TfaMethods.Label(TfaMethod.Unknown));
        }

        [Fact]
        public void Label_unrecognised_enum_value_falls_back_to_empty_string()
        {
            var outOfRange = (TfaMethod)999;

            Assert.Equal(string.Empty, TfaMethods.Label(outOfRange));
        }
    }
}
