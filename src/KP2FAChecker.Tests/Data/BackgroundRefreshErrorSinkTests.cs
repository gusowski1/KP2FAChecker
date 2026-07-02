using System;
using System.Threading.Tasks;
using KP2FAChecker.Data;
using Xunit;

namespace KP2FAChecker.Tests.Data
{
    /// <summary>
    /// TDD (ROT) — Architecture-Assessment 2026-07-02, Achse 4 / Rangliste #2 ("Fehler-Senke
    /// fuer fire-and-forget-Tasks"), mirrored from KPPasskeyChecker.Tests for
    /// <see cref="TfaDirectoryService"/>. <see cref="TfaDirectoryService.Start"/> and
    /// <see cref="TfaDirectoryService.ScheduleTimer"/> currently kick off
    /// <c>Task.Run(() =&gt; RefreshAsync(false))</c> without observing the task's outcome. If an
    /// unexpected exception ever escapes <c>RefreshAsync</c> (e.g. from a <c>DataRefreshed</c>
    /// subscriber), that exception is silently unobserved instead of being surfaced via
    /// <see cref="TfaDirectoryService.LastError"/>.
    ///
    /// <see cref="TfaDirectoryService"/> itself cannot be unit-tested in isolation for this
    /// concern: its constructor is private (only reachable via the static
    /// <c>Initialize(TfaSettingsStore, string)</c> factory), and that factory requires a real
    /// <c>KeePass.Plugins.IPluginHost</c> plus network access via the internally-constructed
    /// <c>TfaApiClient</c> — there is no injection seam today (Immutable-Core: this test suite
    /// does not force one). Per the task's escape hatch, this test targets the smallest
    /// observable unit the fix requires: a guarded task-runner ("error sink") that wraps a
    /// fire-and-forget <see cref="Func{Task}"/> and writes any escaping exception into an
    /// observable slot instead of leaving it unobserved.
    ///
    /// This type (<c>BackgroundRefreshErrorSink</c>) does not exist yet — the test fails to
    /// compile until the coder introduces it and wires <c>TfaDirectoryService.Start</c> /
    /// <c>ScheduleTimer</c> through it (GREEN step). ROT is the intended state right now.
    /// </summary>
    public class BackgroundRefreshErrorSinkTests
    {
        [Fact]
        public async Task Run_writes_the_exception_message_into_LastError_instead_of_leaving_it_unobserved()
        {
            var sink = new BackgroundRefreshErrorSink();

            await sink.Run(() => { throw new InvalidOperationException("boom"); });

            Assert.Equal("boom", sink.LastError);
        }

        [Fact]
        public async Task Run_writes_the_exception_message_when_the_task_itself_throws_asynchronously()
        {
            var sink = new BackgroundRefreshErrorSink();

            await sink.Run(async () =>
            {
                await Task.Delay(1).ConfigureAwait(false);
                throw new InvalidOperationException("boom-async");
            });

            Assert.Equal("boom-async", sink.LastError);
        }

        [Fact]
        public async Task Run_clears_LastError_on_a_subsequent_successful_run()
        {
            var sink = new BackgroundRefreshErrorSink();

            await sink.Run(() => { throw new InvalidOperationException("first failure"); });
            Assert.Equal("first failure", sink.LastError);

            await sink.Run(() => Task.CompletedTask);

            Assert.Null(sink.LastError);
        }

        [Fact]
        public async Task Run_never_lets_the_exception_propagate_out_of_the_awaited_task()
        {
            var sink = new BackgroundRefreshErrorSink();

            Exception thrown = await Record.ExceptionAsync(
                () => sink.Run(() => { throw new InvalidOperationException("must not propagate"); }));

            Assert.Null(thrown);
        }
    }
}
