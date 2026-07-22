using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using KPPasskeyChecker.SelfCheck;
using KeeRadar.Shared.Pgp;

namespace KP2FAChecker.SelfCheck
{
    /// <summary>
    /// Pure-logic self-test harness for KP2FAChecker. Compiled together with the real plugin
    /// sources (Shared + KP2FAChecker) by run-selfcheck.ps1 using the in-box csc (C# 5), so it can
    /// reach internal members like TfaEntryMapper.Map and FormatEntry. It
    /// exercises only logic that has no dependency on a running KeePass process, the network, or
    /// the file system.
    ///
    /// Exit code 0 = all checks passed; exit code 1 = at least one check failed (stops at the
    /// first failure). Every assertion prints a single PASS/FAIL line.
    /// </summary>
    internal static class SelfCheck
    {
        private static int _failures;

        private static int Main()
        {
            Console.WriteLine("KP2FAChecker self-check");
            Console.WriteLine("=======================");

            CheckDirectoryTrustAnchorFingerprint();
            CheckPgpPath();
            CheckPgpInfiniteLoopGuard();

            Console.WriteLine();
            if (_failures == 0)
            {
                Console.WriteLine("All checks passed.");
                return 0;
            }

            Console.WriteLine(_failures + " check(s) FAILED.");
            return 1;
        }

        // --- DirectoryTrustAnchor fingerprint assertion (shared) --------------------------------
        // Delegates to SharedChecks which references the canonical KeeRadar.Shared.Pgp.DirectoryTrustAnchor.
        private static void CheckDirectoryTrustAnchorFingerprint()
        {
            SharedChecks.CheckDirectoryTrustAnchorFingerprint(Section, Assert);
        }

        // --- PGP path --------------------------------------------------------------------------
        // Exercises the full offline verification path against a committed real ".sig" fixture
        // (an RSA-4096 / SHA-512 inline OpenPGP message captured from api.2fa.directory) using the
        // canonical pinned DirectoryTrustAnchor key (not the plugin-local TfaTrustAnchor).
        // No network access: the fixture is read from disk next to the harness .exe.
        // A second pass uses a deliberately corrupted key to prove a wrong key fails closed.
        private static void CheckPgpPath()
        {
            Section("PGP signature path");

            string fixturePath = Path.Combine(
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "fixtures"), "u2f.json.sig");
            byte[] sigBytes = File.ReadAllBytes(fixturePath);

            PgpVerificationResult result = DirectoryTrustAnchor.CreateVerifier().Verify(sigBytes);
            Assert("Verify(fixture) returns valid result with non-null JSON",
                result.IsValid && result.SignedContent != null);

            string json = result.SignedContent != null
                ? new string(result.SignedContent.Select(b => (char)b).ToArray()) : string.Empty;
            Assert("Extracted JSON is valid (non-empty, starts with '{')",
                json.Length > 0 && json.TrimStart()[0] == '{');

            PgpVerificationResult wrongKey =
                new OpenPgpSignatureVerifier(CorruptedKey()).Verify(sigBytes);
            Assert("Verify with wrong key returns invalid result", !wrongKey.IsValid);
        }

        // Builds an RSA public key from the pinned CERT RDATA with a single modulus byte flipped,
        // so it parses cleanly but can never match the real signature (fail-closed wrong-key case).
        private static OpenPgpRsaPublicKey CorruptedKey()
        {
            byte[] rdata = SharedChecks.HexToBytes(DirectoryTrustAnchor.CertRecordHex);
            rdata[rdata.Length - 8] ^= 0xFF; // flip a byte well inside the modulus
            return OpenPgpRsaPublicKey.FromCertRecord(rdata);
        }

        // --- PGP packet-length integer-overflow guard (infinite-loop defence) --------------------
        // Historical incident: a hostile ".sig" only a handful of bytes long could make
        // OpenPgpSignatureVerifier.Verify loop forever (100% CPU, never throwing), because
        // PgpPacketReader computed a negative packet length from a shift that overflows into the
        // sign bit of a 32-bit int, which then slips past the bounds check and moves the parse
        // position backward -- or leaves it unchanged -- instead of forward. This is exactly the
        // kind of non-throwing, non-terminating input that only a wall-clock timeout can observe,
        // so it earns a dedicated case here rather than relying on the ordinary fail-closed
        // assertions above. Verify() runs on a background task with a generous timeout because the
        // defect is non-termination, not a wrong result: a plain call would hang this whole harness
        // instead of failing a single assertion.
        //
        // The verifier lives in the shared tree, so this case is mirrored by hand in both plugins:
        // tools\SelfCheck is not covered by sync-shared.ps1.
        private static void CheckPgpInfiniteLoopGuard()
        {
            Section("PGP packet-length integer-overflow guard (infinite-loop defence)");

            // New format (0xC0 | tag 6, an unhandled Public-Key packet), l0=255 (5-byte length),
            // length bytes 0xFF FF FF FA -> bodyLen = -6. bodyStart is 6, so bodyStart + bodyLen
            // wraps back to exactly 0 -- this single packet's own header position -- so re-parsing
            // it forever reproduces the loop.
            byte[] message = new byte[] { 0xC6, 0xFF, 0xFF, 0xFF, 0xFF, 0xFA };

            Task<PgpVerificationResult> task = Task.Run(
                () => DirectoryTrustAnchor.CreateVerifier().Verify(message));
            bool completedInTime = task.Wait(TimeSpan.FromSeconds(5));

            Assert(
                "Verify(...) on a packet with an overflowing negative length terminates instead of looping forever",
                completedInTime);
            if (completedInTime)
            {
                Assert("Verify(...) on a packet with an overflowing negative length fails closed",
                    !task.Result.IsValid);
            }
        }

        // --- helpers ---------------------------------------------------------------------------
        private static void Section(string title)
        {
            Console.WriteLine();
            Console.WriteLine("[" + title + "]");
        }

        private static void Assert(string description, bool condition)
        {
            if (condition)
            {
                Console.WriteLine("  PASS  " + description);
                return;
            }
            _failures++;
            Console.WriteLine("  FAIL  " + description);
        }
    }
}
