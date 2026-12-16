using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // One offline active-trip slot, separate from completed journeys and machine settings.
    public sealed class ActiveTripStore
    {
        public enum ReadState { Missing, Loaded, RecoveredFromBackup, Corrupt, UnsupportedVersion, IoUnavailable }
        public enum WriteState { Saved, InvalidSnapshot, ExistingDataNeedsReview, IoUnavailable }

        public readonly struct ReadResult
        {
            public ReadState State { get; }
            public ActiveTripSnapshot Snapshot { get; }
            public int DetectedVersion { get; }

            internal ReadResult(ReadState state, ActiveTripSnapshot snapshot = null, int detectedVersion = 0)
            {
                State = state;
                Snapshot = snapshot;
                DetectedVersion = detectedVersion;
            }
        }

        [Serializable]
        private sealed class Header
        {
            // Parsed on its own first, so a newer format can change the shape of all other fields.
            public int schemaVersion = 0;
        }

        [Serializable]
        private sealed class Envelope
        {
            public int schemaVersion;
            public string payload;
            public string sha256;
        }

        public const int SchemaVersion = 1;
        public const string FolderName = "ActiveTrip";
        public const string FileName = "active-trip.json";
        public const int MaxFileBytes = 16 * 1024;
        private const byte ReceiptVersion = 1;
        private static readonly UTF8Encoding Utf8 = new(false, true);
        private readonly string directory;

        public ActiveTripStore(string rootDirectory)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory)) throw new ArgumentException("A save root is required", nameof(rootDirectory));
            directory = Path.Combine(Path.GetFullPath(rootDirectory), FolderName);
        }

        public string FilePath => Path.Combine(directory, FileName);
        public string BackupPath => FilePath + ".bak";
        private string WriterLockPath => FilePath + ".lock";

        // Read-only recovery. Only missing or corrupt primary permits a fallback; a newer (or inaccessible)
        // primary always reports the issue, even when there is a usable old backup. No repair or save on Load.
        public ReadResult Load()
        {
            ReadResult main = ReadAt(FilePath);
            if (main.State != ReadState.Missing && main.State != ReadState.Corrupt) return main;

            ReadResult backup = ReadAt(BackupPath);
            if (backup.State == ReadState.Loaded)
                return new ReadResult(ReadState.RecoveredFromBackup, backup.Snapshot, backup.DetectedVersion);
            if (backup.State != ReadState.Missing) return backup;
            return main;
        }

        public WriteState Save(ActiveTripSnapshot snapshot)
        {
            if (!ActiveTripSnapshot.IsValid(snapshot)) return WriteState.InvalidSnapshot;

            string temp = null;
            try
            {
                // Lock sibling remains in place when the stream is closed. Opened exclusively by cooperating writers,
                // never truncated; not used for reads (the primary name is swapped atomically).
                Directory.CreateDirectory(directory);
                using var writer = new FileStream(WriterLockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

                // Do not overwrite unrecognized/corrupt existing data or silently repair on autosave.
                ReadResult main = ReadAt(FilePath);
                ReadResult backup = ReadAt(BackupPath);
                if (main.State == ReadState.IoUnavailable || backup.State == ReadState.IoUnavailable)
                    return WriteState.IoUnavailable;
                bool brandNew = main.State == ReadState.Missing && backup.State == ReadState.Missing;
                bool hasKnownPrimary = main.State == ReadState.Loaded
                    && (backup.State == ReadState.Missing || backup.State == ReadState.Loaded);
                if (!brandNew && !hasKnownPrimary) return WriteState.ExistingDataNeedsReview;

                string payload = JsonUtility.ToJson(snapshot);
                var envelope = new Envelope { schemaVersion = SchemaVersion, payload = payload, sha256 = Hash(payload) };
                byte[] bytes = Utf8.GetBytes(JsonUtility.ToJson(envelope));
                if (bytes.Length == 0 || bytes.Length > MaxFileBytes) return WriteState.InvalidSnapshot;

                // Same directory as the primary: no cross-volume move. Never use a fixed temp path or truncate a
                // prior staging file. Flush data to disk and run the real reader before publishing the new file.
                string candidate = Path.Combine(directory, $".{FileName}.{Guid.NewGuid():N}.tmp");
                using (var output = new FileStream(candidate, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    temp = candidate; // only an owned staging file is cleaned up on failure
                    output.Write(bytes, 0, bytes.Length);
                    output.Flush(flushToDisk: true);
                }
                if (ReadAt(temp).State != ReadState.Loaded) return WriteState.IoUnavailable;

                if (brandNew)
                    File.Move(temp, FilePath); // no overwrite allowed for first publication
                else
                    File.Replace(temp, FilePath, BackupPath); // atomically publish and preserve previously valid primary
                temp = null;
                return WriteState.Saved;
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                // No unlink/rename fallback if the platform cannot perform the atomic update.
                return WriteState.IoUnavailable;
            }
            finally
            {
                if (temp != null)
                {
                    try { File.Delete(temp); }
                    catch (Exception ex) when (IsFileError(ex)) { /* unpublished staging is never a readable slot */ }
                }
            }
        }

        // The completed journal is authoritative first. These one-byte receipts preserve its GUIDs when
        // the single latest-journal entry is replaced. Default to refusing restore on any ambiguous I/O.
        private string ReceiptPath(string tripId) => Path.Combine(directory, $"completed-{tripId}.receipt");

        internal bool TryReadRetirement(string tripId, out bool retired)
        {
            retired = false;
            if (!ActiveTripSnapshot.IsTripId(tripId)) return false;
            try
            {
                using var input = new FileStream(ReceiptPath(tripId), FileMode.Open, FileAccess.Read, FileShare.Read);
                // The publishing step writes a flushed, complete token and renames it. Short/unknown data is not absence.
                retired = input.Length == 1 && input.ReadByte() == ReceiptVersion;
                return retired;
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is DirectoryNotFoundException)
            {
                return true;
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                return false;
            }
        }

        internal bool TryRetireCompletedTrip(string tripId)
        {
            if (!TryReadRetirement(tripId, out bool retired)) return false;
            if (retired) return true;

            string temp = null;
            try
            {
                Directory.CreateDirectory(directory);
                string candidate = Path.Combine(directory, $".completed-{Guid.NewGuid():N}.tmp");
                using (var output = new FileStream(candidate, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    temp = candidate;
                    output.WriteByte(ReceiptVersion);
                    output.Flush(flushToDisk: true);
                }
                File.Move(temp, ReceiptPath(tripId));
                temp = null;
                return true;
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                // Another cooperating publisher may already have installed the same receipt.
                return TryReadRetirement(tripId, out retired) && retired;
            }
            finally
            {
                if (temp != null)
                {
                    try { File.Delete(temp); }
                    catch (Exception ex) when (IsFileError(ex)) { /* unpublished staging is not a receipt */ }
                }
            }
        }

        private static ReadResult ReadAt(string path)
        {
            byte[] bytes;
            try
            {
                // Allow readers to overlap a rename on Windows. A reader sees a single opened file, never half of each.
                using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                long length = input.Length;
                if (length <= 0 || length > MaxFileBytes) return new ReadResult(ReadState.Corrupt);
                bytes = new byte[(int)length];
                for (int read = 0; read < bytes.Length;)
                {
                    int count = input.Read(bytes, read, bytes.Length - read);
                    if (count == 0) return new ReadResult(ReadState.Corrupt);
                    read += count;
                }
                if (input.ReadByte() != -1) return new ReadResult(ReadState.Corrupt);
            }
            catch (Exception ex) when (ex is FileNotFoundException || ex is DirectoryNotFoundException)
            {
                return new ReadResult(ReadState.Missing);
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                return new ReadResult(ReadState.IoUnavailable);
            }

            try
            {
                string json = Utf8.GetString(bytes).Trim();
                if (!IsJsonObject(json)) return new ReadResult(ReadState.Corrupt);
                Header header = JsonUtility.FromJson<Header>(json);
                if (header == null || header.schemaVersion <= 0) return new ReadResult(ReadState.Corrupt);
                if (header.schemaVersion != SchemaVersion)
                    return new ReadResult(ReadState.UnsupportedVersion, detectedVersion: header.schemaVersion);

                Envelope envelope = JsonUtility.FromJson<Envelope>(json);
                // Schema 1 has a canonical compact outer object, written by this store. Reject duplicate/unknown
                // wrapper fields or trailing objects rather than accepting a forgiving partial JSON parse.
                if (envelope == null || !IsJsonObject(envelope.payload) || envelope.sha256 != Hash(envelope.payload)
                    || json != JsonUtility.ToJson(envelope))
                    return new ReadResult(ReadState.Corrupt);

                // FromJsonOverwrite retains deliberately invalid sentinels for missing fields. FromJson by itself
                // would supply zeros and make omitted fields like empty bottle and heading look legitimate.
                var snapshot = new ActiveTripSnapshot();
                JsonUtility.FromJsonOverwrite(envelope.payload, snapshot);
                if (!ActiveTripSnapshot.IsValid(snapshot)) return new ReadResult(ReadState.Corrupt);
                return new ReadResult(ReadState.Loaded, snapshot, SchemaVersion);
            }
            catch (ArgumentException)
            {
                return new ReadResult(ReadState.Corrupt); // invalid UTF-8 / malformed JSON
            }
        }

        private static bool IsJsonObject(string text) =>
            !string.IsNullOrEmpty(text) && text[0] == '{' && text[text.Length - 1] == '}';

        private static string Hash(string payload)
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Utf8.GetBytes(payload)));
        }

        private static bool IsFileError(Exception ex) =>
            ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException
            || ex is NotSupportedException || ex is System.Security.SecurityException;
    }
}
