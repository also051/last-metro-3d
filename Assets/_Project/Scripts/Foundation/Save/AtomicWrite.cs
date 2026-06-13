// ============================================================================
// AtomicWrite.cs — Last Metro Foundation
// ============================================================================
// Atomic file write strategy for save data.
// Three-layer pattern: .tmp → verify → File.Replace → .bak
// ADR-0002: Save System — Atomic Write Strategy.
// ============================================================================

using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace LastMetro.Foundation
{
    public static class AtomicWrite
    {
        /// <summary>
        /// Synchronous atomic write. Use in tests and non-async contexts.
        /// </summary>
        public static void WriteToFile(string filePath, string json)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentNullException(nameof(filePath));
            if (json == null)
                throw new ArgumentNullException(nameof(json));

            string tmpPath = filePath + ".tmp";
            string bakPath = filePath + ".bak";

            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(tmpPath, json);

            string verify = File.ReadAllText(tmpPath);
            if (verify != json)
            {
                TryDelete(tmpPath);
                throw new SaveVerificationException(
                    $"Verification failed for '{filePath}': written content does not match source.");
            }

            if (File.Exists(filePath))
                File.Replace(tmpPath, filePath, bakPath);
            else
                File.Move(tmpPath, filePath);
        }

        /// <summary>
        /// Synchronous backup recovery.
        /// </summary>
        public static string TryRecoverFromBackup(string filePath)
        {
            string bakPath = filePath + ".bak";
            if (!File.Exists(bakPath))
                return null;
            try
            {
                return File.ReadAllText(bakPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"AtomicWrite: Failed to read backup '{bakPath}': {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Atomically write JSON to a file. Uses .tmp staging + verify + File.Replace.
        /// On first write (no existing file), uses File.Move.
        /// </summary>
        /// <param name="filePath">Target file path.</param>
        /// <param name="json">JSON string to write.</param>
        public static async Task WriteToFileAsync(string filePath, string json)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentNullException(nameof(filePath));
            if (json == null)
                throw new ArgumentNullException(nameof(json));

            string tmpPath = filePath + ".tmp";
            string bakPath = filePath + ".bak";

            // Ensure parent directory exists
            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            // Layer 1: Write to staging (.tmp)
            await File.WriteAllTextAsync(tmpPath, json);

            // Layer 2: Verify — read back and compare
            string verify = await File.ReadAllTextAsync(tmpPath);
            if (verify != json)
            {
                // Clean up failed .tmp
                TryDelete(tmpPath);
                throw new SaveVerificationException(
                    $"Verification failed for '{filePath}': written content does not match source.");
            }

            // Layer 3: Atomic swap
            if (File.Exists(filePath))
            {
                // File.Replace is atomic on Windows (ReplaceFileW) and POSIX (rename)
                File.Replace(tmpPath, filePath, bakPath);
            }
            else
            {
                // First save — no existing file to replace
                File.Move(tmpPath, filePath);
            }
        }

        /// <summary>
        /// Recover save data from .bak file (crash recovery).
        /// Returns null if no backup exists.
        /// </summary>
        public static async Task<string> TryRecoverFromBackupAsync(string filePath)
        {
            string bakPath = filePath + ".bak";

            if (!File.Exists(bakPath))
                return null;

            try
            {
                return await File.ReadAllTextAsync(bakPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"AtomicWrite: Failed to read backup '{bakPath}': {ex.Message}");
                return null;
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch
            {
                // Best-effort cleanup — don't mask the original error
            }
        }
    }

    /// <summary>
    /// Thrown when written content doesn't match the source after verification.
    /// </summary>
    public class SaveVerificationException : Exception
    {
        public SaveVerificationException(string message) : base(message) { }
        public SaveVerificationException(string message, Exception inner) : base(message, inner) { }
    }
}
