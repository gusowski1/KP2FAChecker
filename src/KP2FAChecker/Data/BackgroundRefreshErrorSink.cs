using System;
using System.Threading.Tasks;

namespace KP2FAChecker.Data
{
    /// <summary>
    /// Guards a fire-and-forget background task so an escaping exception is never left unobserved.
    /// <see cref="TfaDirectoryService.Start"/> and <see cref="TfaDirectoryService.ScheduleTimer"/>
    /// kick off <c>Task.Run(() =&gt; RefreshAsync(false))</c> without awaiting the result; if an
    /// unexpected exception ever escaped <c>RefreshAsync</c> outside its own fail-soft/cache-fallback
    /// branches (e.g. from a <see cref="TfaDirectoryService.DataRefreshed"/> subscriber), it would
    /// previously be silently unobserved. This sink funnels that outcome into an observable
    /// <see cref="LastError"/> slot instead, while never propagating the exception to the caller —
    /// callers can <c>await sink.Run(...)</c> without a try/catch of their own.
    ///
    /// This is intentionally separate from <see cref="TfaDirectoryService.LastError"/>: that property
    /// already reflects fail-soft outcomes reported by <c>RefreshAsync</c> itself (e.g. a failed HTTP
    /// fetch that fell back to cache) and must not be reinterpreted here. This sink only covers the
    /// previously-unobserved fire-and-forget edge around the <c>Task.Run</c> call sites.
    ///
    /// Mirrored from KPPasskeyChecker.Data.BackgroundRefreshErrorSink (Architecture-Assessment
    /// 2026-07-02, Achse 4 / Rangliste #2). This type is plugin-local (KP2FAChecker.Data), not
    /// Shared — it is mirrored by hand in both plugins rather than synced via sync-shared.ps1.
    /// </summary>
    public sealed class BackgroundRefreshErrorSink
    {
        public string LastError { get; private set; }

        /// <summary>
        /// Invokes <paramref name="action"/> and awaits the returned task. Any exception — thrown
        /// synchronously while building the task, or surfaced asynchronously while awaiting it — is
        /// caught, its message recorded in <see cref="LastError"/>, and never rethrown. A successful
        /// run clears <see cref="LastError"/>.
        /// </summary>
        public async Task Run(Func<Task> action)
        {
            try
            {
                await action().ConfigureAwait(false);
                LastError = null;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
        }
    }
}
