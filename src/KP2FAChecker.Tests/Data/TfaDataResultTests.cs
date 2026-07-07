using System;
using System.Collections.Generic;
using KP2FAChecker.Data;
using Xunit;

namespace KP2FAChecker.Tests.Data
{
    /// <summary>
    /// Full public-surface coverage for the <see cref="TfaDataResult"/> DTO/aggregate. Covers
    /// property round-tripping (Directory, IsFromCache, IsStale, FetchedAt, ErrorMessage) and the
    /// <see cref="TfaDataResult.IsSuccess"/> logic (true iff Directory is non-null), independent of
    /// any real fetch/cache path.
    /// </summary>
    public class TfaDataResultTests
    {
        [Fact]
        public void Default_instance_has_null_directory_and_IsSuccess_false()
        {
            var result = new TfaDataResult();

            Assert.Null(result.Directory);
            Assert.False(result.IsSuccess);
        }

        [Fact]
        public void IsSuccess_is_true_when_Directory_is_assigned()
        {
            TfaDirectory directory = TfaDirectory.Build(new Dictionary<string, object>());

            var result = new TfaDataResult { Directory = directory };

            Assert.True(result.IsSuccess);
        }

        [Fact]
        public void IsSuccess_is_false_when_Directory_is_explicitly_null()
        {
            var result = new TfaDataResult { Directory = null };

            Assert.False(result.IsSuccess);
        }

        [Fact]
        public void IsSuccess_does_not_depend_on_ErrorMessage_being_set()
        {
            // A successful cached-fallback result may still carry a non-null ErrorMessage (e.g. the
            // transport error that triggered the fallback) alongside a valid Directory.
            TfaDirectory directory = TfaDirectory.Build(new Dictionary<string, object>());

            var result = new TfaDataResult
            {
                Directory = directory,
                ErrorMessage = "network unreachable, served from cache"
            };

            Assert.True(result.IsSuccess);
            Assert.Equal("network unreachable, served from cache", result.ErrorMessage);
        }

        [Fact]
        public void Properties_round_trip_the_assigned_values()
        {
            TfaDirectory directory = TfaDirectory.Build(new Dictionary<string, object>());
            DateTimeOffset fetchedAt = new DateTimeOffset(2026, 7, 4, 12, 0, 0, TimeSpan.Zero);

            var result = new TfaDataResult
            {
                Directory = directory,
                IsFromCache = true,
                IsStale = true,
                FetchedAt = fetchedAt,
                ErrorMessage = "stale cached copy"
            };

            Assert.Same(directory, result.Directory);
            Assert.True(result.IsFromCache);
            Assert.True(result.IsStale);
            Assert.Equal(fetchedAt, result.FetchedAt);
            Assert.Equal("stale cached copy", result.ErrorMessage);
        }

        [Fact]
        public void IsFromCache_and_IsStale_default_to_false()
        {
            var result = new TfaDataResult();

            Assert.False(result.IsFromCache);
            Assert.False(result.IsStale);
        }

        [Fact]
        public void ErrorMessage_defaults_to_null()
        {
            var result = new TfaDataResult();

            Assert.Null(result.ErrorMessage);
        }

        [Fact]
        public void FetchedAt_defaults_to_the_DateTimeOffset_default_value()
        {
            var result = new TfaDataResult();

            Assert.Equal(default(DateTimeOffset), result.FetchedAt);
        }
    }
}
