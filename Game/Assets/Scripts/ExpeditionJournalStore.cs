using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // The single most recent legitimate ValleyTrail round trip, as written to disk.
    [Serializable]
    public sealed class ExpeditionJournalEntry
    {
        public int schemaVersion;
        public string tripId; // Optional completion receipt; existing v1 files do not have one.
        public string route;
        public string outboundTrail;
        public string returnTrail;
        public float distanceMeters;
        public double durationSeconds;
        public int checkpointsCompleted;
        public int checkpointsTotal;
        // Optional in the existing v1 receipt. Zero/absent means not reliably measured, not zero climb.
        public int walkedAscentCentimetres;
        internal const int MaxAscentCentimetres = (int)(RoundTripAscent.MaxMetres * 100f);
        internal const int MinAscentCentimetres = 35;
        internal float? WalkedAscentMetres =>
            walkedAscentCentimetres >= MinAscentCentimetres && walkedAscentCentimetres <= MaxAscentCentimetres
                ? walkedAscentCentimetres * .01f : null;

        internal static int EncodeWalkedAscent(float? metres) =>
            metres is float measured && float.IsFinite(measured)
                && measured >= MinAscentCentimetres * .01f && measured <= RoundTripAscent.MaxMetres
                ? (int)Math.Round(measured * 100d, MidpointRounding.AwayFromZero) : 0;
    }

    // Small versioned, project-local save. Never replaces an unreadable file without first keeping a copy of it.
    public sealed class ExpeditionJournalStore
    {
        public enum LoadState
        {
            Empty,
            Loaded,
            Unreadable
        }

        public const int SchemaVersion = 1;
        public const string RouteId = "ValleyTrail";
        public const string FileName = "expedition-journal.json";
        private const string FolderName = "Journal";
        private const int MaxFileBytes = 16 * 1024;
        private const int MaxBackups = 20;

        private readonly string directory;

        public ExpeditionJournalStore(string rootDirectory)
        {
            directory = Path.Combine(rootDirectory, FolderName);
        }

        public string FilePath => Path.Combine(directory, FileName);
        public LoadState State { get; private set; } = LoadState.Empty;
        public ExpeditionJournalEntry Entry { get; private set; }
        public string LastPreservedCopy { get; private set; }

        public void Load()
        {
            Entry = null;
            State = LoadState.Empty;
            try
            {
                var info = new FileInfo(FilePath);
                if (!info.Exists)
                {
                    return;
                }
                if (info.Length > MaxFileBytes)
                {
                    State = LoadState.Unreadable;
                    return;
                }

                string json = File.ReadAllText(FilePath, Encoding.UTF8);
                ExpeditionJournalEntry entry = string.IsNullOrWhiteSpace(json) ? null
                    : JsonUtility.FromJson<ExpeditionJournalEntry>(json);
                if (IsValid(entry))
                {
                    Entry = entry;
                    State = LoadState.Loaded;
                }
                else
                {
                    State = LoadState.Unreadable;
                }
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is ArgumentException || exception is NotSupportedException)
            {
                State = LoadState.Unreadable;
            }
        }

        // Writes via a temporary file and keeps any unreadable or unsupported file as a numbered copy first.
        public bool TrySave(ExpeditionJournalEntry entry, out string error)
        {
            error = null;
            if (!IsValid(entry))
            {
                error = "invalid entry";
                return false;
            }

            string temp = FilePath + ".tmp";
            try
            {
                Directory.CreateDirectory(directory);
                if (State == LoadState.Unreadable && File.Exists(FilePath))
                {
                    string copy = NextPreservedCopyPath();
                    if (copy == null)
                    {
                        error = "no free slot to preserve unreadable journal";
                        return false;
                    }
                    File.Move(FilePath, copy);
                    LastPreservedCopy = Path.GetFileName(copy);
                }

                File.WriteAllText(temp, JsonUtility.ToJson(entry, true), new UTF8Encoding(false));
                if (File.Exists(FilePath))
                {
                    File.Replace(temp, FilePath, null);
                }
                else
                {
                    File.Move(temp, FilePath);
                }

                Entry = entry;
                State = LoadState.Loaded;
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is ArgumentException || exception is NotSupportedException
                || exception is PlatformNotSupportedException)
            {
                error = exception.GetType().Name;
                try
                {
                    if (File.Exists(temp)) File.Delete(temp);
                }
                catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException)
                {
                    // Leaving a stray temp file is harmless; the journal itself was not touched.
                }
                return false;
            }
        }

        private string NextPreservedCopyPath()
        {
            for (int i = 1; i <= MaxBackups; i++)
            {
                string candidate = Path.Combine(directory, $"expedition-journal.unreadable-{i}.json");
                if (!File.Exists(candidate))
                {
                    return candidate;
                }
            }
            return null;
        }

        public static bool IsValid(ExpeditionJournalEntry entry)
        {
            return entry != null
                && entry.schemaVersion == SchemaVersion
                && (string.IsNullOrEmpty(entry.tripId) || ActiveTripSnapshot.IsTripId(entry.tripId))
                && entry.route == RouteId
                && IsKnownTrail(entry.outboundTrail)
                && IsKnownTrail(entry.returnTrail)
                && float.IsFinite(entry.distanceMeters) && entry.distanceMeters > 0f && entry.distanceMeters < 100000f
                && double.IsFinite(entry.durationSeconds) && entry.durationSeconds > 0d && entry.durationSeconds < 1000000d
                && entry.checkpointsTotal == 3
                && entry.checkpointsCompleted == entry.checkpointsTotal;
        }

        private static bool IsKnownTrail(string trail)
        {
            return trail == nameof(PrototypeRoute.Trail.Direct) || trail == nameof(PrototypeRoute.Trail.Gentle)
                || trail == nameof(PrototypeRoute.Trail.Mixed) || trail == nameof(PrototypeRoute.Trail.None);
        }
    }
    // On-disk shape of the optional history sidecar. Oldest first; each element is an unchanged v1 receipt.
    [Serializable]
    internal sealed class ExpeditionJournalHistoryFile
    {
        public int schemaVersion;
        public ExpeditionJournalEntry[] entries;
    }

    // Optional, display-only archive of earlier completed ValleyTrail receipts, in its own sidecar next to the journal.
    // ExpeditionJournalStore.Entry stays the single authoritative latest receipt: nothing that decides completion,
    // continuation, retirement or rewards reads this class. A missing, unreadable or unwritable sidecar only hides history.
    public sealed class ExpeditionJournalHistory
    {
        public enum LoadState { Empty, Loaded, Unreadable }
        internal enum ArchiveResult { Archived, AlreadyKept, Full, Unreadable, Invalid, Failed }

        public const int SchemaVersion = 1;
        public const string FileName = "expedition-history.json";
        // Bounded capture, never rotation: once full, newer predecessors are simply not archived (no receipt is dropped).
        public const int MaxEntries = 20;
        private const int MaxFileBytes = 48 * 1024;
        private const string FolderName = "Journal";

        private readonly string directory;
        private ExpeditionJournalEntry[] entries = Array.Empty<ExpeditionJournalEntry>();

        public ExpeditionJournalHistory(string rootDirectory)
        {
            directory = Path.Combine(rootDirectory, FolderName);
        }

        public string FilePath => Path.Combine(directory, FileName);
        public LoadState State { get; private set; } = LoadState.Empty;
        public int Count => entries.Length;

        // Newest first. Index 0 is the most recently archived predecessor.
        internal ExpeditionJournalEntry NewestFirst(int index) => entries[entries.Length - 1 - index];

        // Cooperating writers (Editor play session and built .app on one profile) serialize the whole read, append and
        // publish on this persistent, empty, dot-prefixed sibling, opened FileShare.None. It is created once and never
        // deleted or truncated, so no writer can remove a lock another writer holds. Readers and the latest journal never use it.
        public const string LockFileName = ".expedition-history.lock";
        public string LockPath => Path.Combine(directory, LockFileName);

        private static readonly UTF8Encoding StrictUtf8 = new(false, true);
        private byte[] loadedBytes; // exactly what Load read; null when there was no sidecar file
        // Private test seam: runs after staging, before the fingerprint check and publish (set only by native checks).
#pragma warning disable CS0649 // assigned by reflection in the native checks only
        private Action beforePublish;
#pragma warning restore CS0649

        // Read-only. Any doubt about the file makes the whole history Unreadable: it is then neither shown nor rewritten.
        public void Load()
        {
            entries = Array.Empty<ExpeditionJournalEntry>();
            State = LoadState.Empty;
            loadedBytes = null;
            try
            {
                if (!File.Exists(FilePath)) return;
                byte[] bytes = ReadSidecarBytes(FilePath);
                ExpeditionJournalEntry[] parsed = bytes == null ? null : Parse(StrictUtf8.GetString(bytes));
                if (parsed == null) { State = LoadState.Unreadable; return; }
                entries = parsed;
                loadedBytes = bytes;
                State = LoadState.Loaded;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is ArgumentException || exception is NotSupportedException)
            {
                State = LoadState.Unreadable;
            }
        }

        // Whole file in one shared-read open, or null when empty or over the cap. Missing files throw (FileNotFound).
        private static byte[] ReadSidecarBytes(string path)
        {
            using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            long length = input.Length;
            if (length <= 0 || length > MaxFileBytes) return null;
            var bytes = new byte[(int)length];
            for (int read = 0; read < bytes.Length;)
            {
                int count = input.Read(bytes, read, bytes.Length - read);
                if (count == 0) return null;
                read += count;
            }
            return input.ReadByte() == -1 ? bytes : null;
        }

        // True only if the sidecar is byte-for-byte what Load saw (or still absent when Load saw none).
        private bool SidecarUnchangedSinceLoad()
        {
            try
            {
                if (loadedBytes == null) return !File.Exists(FilePath) && !Directory.Exists(FilePath);
                byte[] now = ReadSidecarBytes(FilePath);
                if (now == null || now.Length != loadedBytes.Length) return false;
                for (int i = 0; i < now.Length; i++) if (now[i] != loadedBytes[i]) return false;
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                return false;
            }
        }

        // Strict, bounded preflight before JsonUtility, which would silently take the last of duplicate keys, ignore
        // unknown keys and stop at the first complete object; a later rewrite would then erase those bytes. Accepts
        // exactly the tokens our writer produces: one object with schemaVersion (an Int32 integer) and entries (an array
        // of receipt objects whose fields each carry their exact JsonUtility token type), no duplicate key, nothing but
        // whitespace after it. A wrong token type would otherwise be coerced or defaulted by JsonUtility and the bytes
        // changed on the next append. Anything else is Unreadable, so the file is kept byte-for-byte.
        internal static bool StrictShape(string json)
        {
            if (json == null || json.Length > MaxFileBytes) return false;
            var scan = new StrictScanner(json);
            if (!scan.TopLevel()) return false;
            scan.SkipSpace();
            return scan.AtEnd;
        }

        private struct StrictScanner
        {
            private readonly string text;
            private int at;

            public StrictScanner(string json)
            {
                text = json;
                at = 0;
            }

            public bool AtEnd => at == text.Length;

            public void SkipSpace()
            {
                while (at < text.Length && (text[at] == ' ' || text[at] == '\t' || text[at] == '\n' || text[at] == '\r')) at++;
            }

            private bool Take(char c)
            {
                SkipSpace();
                if (at >= text.Length || text[at] != c) return false;
                at++;
                return true;
            }

            private bool Peek(char c)
            {
                SkipSpace();
                return at < text.Length && text[at] == c;
            }

            public bool TopLevel()
            {
                bool version = false, list = false;
                if (!Take('{')) return false;
                if (Peek('}')) return false;
                do
                {
                    if (!ReadString(out string key) || !Take(':')) return false;
                    if (key == "schemaVersion")
                    {
                        if (version) return false;
                        version = true;
                        SkipSpace();
                        if (!Int32Token()) return false;
                    }
                    else if (key == "entries")
                    {
                        if (list) return false;
                        list = true;
                        if (!Take('[')) return false;
                        if (!Take(']'))
                        {
                            do
                            {
                                if (!Receipt()) return false;
                            }
                            while (Take(','));
                            if (!Take(']')) return false;
                        }
                    }
                    else return false;
                }
                while (Take(','));
                return Take('}') && version && list;
            }

            // One receipt: each key at most once, each a known ExpeditionJournalEntry field with the token type JsonUtility
            // writes for it. Optional fields (tripId, walkedAscentCentimetres) may be absent, as in older receipts;
            // required values are then checked by ExpeditionJournalStore.IsValid after decoding.
            private bool Receipt()
            {
                if (!Take('{')) return false;
                if (Take('}')) return true;
                int seen = 0;
                do
                {
                    if (!ReadString(out string key) || !Take(':')) return false;
                    int bit;
                    bool ok;
                    SkipSpace();
                    switch (key)
                    {
                        // Integers: an exact JSON integer that fits Int32. Ascent is any Int32 as in the stock latest
                        // receipt it is copied from; display already treats 0 or out-of-range as not measured.
                        case "schemaVersion": bit = 1; ok = Int32Token(); break;
                        case "checkpointsCompleted": bit = 2; ok = Int32Token(); break;
                        case "checkpointsTotal": bit = 4; ok = Int32Token(); break;
                        case "walkedAscentCentimetres": bit = 8; ok = Int32Token(); break;
                        // Strings: JsonUtility writes a null string as "", never the null literal.
                        case "tripId": bit = 16; ok = ReadString(out _); break;
                        case "route": bit = 32; ok = ReadString(out _); break;
                        case "outboundTrail": bit = 64; ok = ReadString(out _); break;
                        case "returnTrail": bit = 128; ok = ReadString(out _); break;
                        // Real numbers: JSON grammar, then finite in the field's own width (float / double).
                        case "distanceMeters": bit = 256; ok = RealToken(single: true); break;
                        case "durationSeconds": bit = 512; ok = RealToken(single: false); break;
                        default: return false;
                    }
                    if (!ok || (seen & bit) != 0) return false;
                    seen |= bit;
                }
                while (Take(','));
                return Take('}');
            }

            // -?(0|[1-9][0-9]*) with no fraction or exponent, parsed as Int32 (overflow rejected); "-0" is not ours.
            private bool Int32Token()
            {
                int start = at;
                if (at < text.Length && text[at] == '-') at++;
                if (at < text.Length && text[at] == '0') at++;
                else if (!Digits()) return false;
                if (at < text.Length && (text[at] == '.' || text[at] == 'e' || text[at] == 'E')) return false;
                string token = text.Substring(start, at - start);
                return token != "-0" && int.TryParse(token, System.Globalization.NumberStyles.AllowLeadingSign,
                    System.Globalization.CultureInfo.InvariantCulture, out _);
            }

            private bool RealToken(bool single)
            {
                int start = at;
                if (!Number()) return false;
                string token = text.Substring(start, at - start);
                const System.Globalization.NumberStyles style = System.Globalization.NumberStyles.Float;
                System.Globalization.CultureInfo invariant = System.Globalization.CultureInfo.InvariantCulture;
                return single
                    ? float.TryParse(token, style, invariant, out float f) && float.IsFinite(f)
                    : double.TryParse(token, style, invariant, out double d) && double.IsFinite(d);
            }

            // JSON number grammar: -?(0|[1-9][0-9]*)(\.[0-9]+)?([eE][+-]?[0-9]+)?
            private bool Number()
            {
                int start = at;
                if (at < text.Length && text[at] == '-') at++;
                if (at < text.Length && text[at] == '0') at++;
                else if (!Digits()) return false;
                if (at < text.Length && text[at] == '.')
                {
                    at++;
                    if (!Digits()) return false;
                }
                if (at < text.Length && (text[at] == 'e' || text[at] == 'E'))
                {
                    at++;
                    if (at < text.Length && (text[at] == '+' || text[at] == '-')) at++;
                    if (!Digits()) return false;
                }
                return at > start;
            }

            private bool Digits()
            {
                int start = at;
                while (at < text.Length && text[at] >= '0' && text[at] <= '9') at++;
                return at > start;
            }

            private bool ReadString(out string value)
            {
                value = null;
                SkipSpace();
                if (at >= text.Length || text[at] != '"') return false;
                var builder = new StringBuilder();
                for (at++; at < text.Length; at++)
                {
                    char c = text[at];
                    if (c == '"')
                    {
                        at++;
                        value = builder.ToString();
                        return true;
                    }
                    if (c < ' ') return false;
                    if (c != '\\')
                    {
                        builder.Append(c);
                        continue;
                    }
                    if (++at >= text.Length) return false;
                    switch (text[at])
                    {
                        case '"': builder.Append('"'); break;
                        case '\\': builder.Append('\\'); break;
                        case '/': builder.Append('/'); break;
                        case 'b': builder.Append('\b'); break;
                        case 'f': builder.Append('\f'); break;
                        case 'n': builder.Append('\n'); break;
                        case 'r': builder.Append('\r'); break;
                        case 't': builder.Append('\t'); break;
                        case 'u':
                            if (at + 4 >= text.Length) return false;
                            int code = 0;
                            for (int i = 1; i <= 4; i++)
                            {
                                int digit = HexValue(text[at + i]);
                                if (digit < 0) return false;
                                code = code * 16 + digit;
                            }
                            builder.Append((char)code);
                            at += 4;
                            break;
                        default: return false;
                    }
                }
                return false;
            }

            private static int HexValue(char c) =>
                c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'f' ? c - 'a' + 10 : c >= 'A' && c <= 'F' ? c - 'A' + 10 : -1;
        }

        // Null when anything is off: wrong version, too many entries, an invalid receipt, or two copies of one trip.
        internal static ExpeditionJournalEntry[] Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || !StrictShape(json)) return null;
            ExpeditionJournalHistoryFile file = JsonUtility.FromJson<ExpeditionJournalHistoryFile>(json);
            if (file == null || file.schemaVersion != SchemaVersion || file.entries == null
                || file.entries.Length > MaxEntries) return null;
            for (int i = 0; i < file.entries.Length; i++)
            {
                if (!ExpeditionJournalStore.IsValid(file.entries[i])) return null;
                for (int j = 0; j < i; j++)
                    if (SameReceipt(file.entries[i], file.entries[j])) return null;
            }
            return file.entries;
        }

        // Called only after a newer completion was durably written as the latest receipt. Keeps the receipt it replaced.
        // Never touches the latest journal file or its lock; never overwrites an unreadable or externally changed
        // sidecar; never deletes a receipt. Any refusal leaves only the latest receipt updated.
        internal ArchiveResult TryArchive(ExpeditionJournalEntry replaced, ExpeditionJournalEntry current)
        {
            if (!ExpeditionJournalStore.IsValid(replaced)) return ArchiveResult.Invalid;
            if (SameReceipt(replaced, current)) return ArchiveResult.AlreadyKept; // the current trip is never history

            FileStream writerLock = null;
            string temp = null;
            try
            {
                Directory.CreateDirectory(directory);
                // No waiting: a busy lock means another writer is mid-append, and this predecessor is simply not kept.
                writerLock = new FileStream(LockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                // Unity's Mono does not enforce FileShare.None between processes; an explicit byte-range lock does
                // (refused with IOException while another process holds it). Taken before any sidecar read. A platform
                // without it fails closed for history only (caught below); the stream is disposed in finally either way.
                writerLock.Lock(0, 1);

                Load(); // decide from the file as it is now, under the lock, not from a stale copy
                if (State == LoadState.Unreadable) return ArchiveResult.Unreadable;
                foreach (ExpeditionJournalEntry kept in entries)
                    if (SameReceipt(kept, replaced)) return ArchiveResult.AlreadyKept;
                if (entries.Length >= MaxEntries) return ArchiveResult.Full;

                var next = new ExpeditionJournalEntry[entries.Length + 1];
                Array.Copy(entries, next, entries.Length);
                next[entries.Length] = Clone(replaced);
                string json = JsonUtility.ToJson(new ExpeditionJournalHistoryFile { schemaVersion = SchemaVersion, entries = next });
                byte[] bytes = StrictUtf8.GetBytes(json);
                if (bytes.Length > MaxFileBytes || Parse(json) == null) return ArchiveResult.Failed;

                // A unique same-folder staging file, flushed, then published in one rename. A crash leaves at most a
                // dot-prefixed .tmp that is never read as history; the previous sidecar stays intact until the swap.
                string candidate = Path.Combine(directory, $".expedition-history.{Guid.NewGuid():N}.tmp");
                using (var output = new FileStream(candidate, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    temp = candidate;
                    output.Write(bytes, 0, bytes.Length);
                    output.Flush(flushToDisk: true);
                }
                beforePublish?.Invoke();
                // Fail closed if anything outside this lock (a text editor, an older copy, the player) changed the bytes.
                if (!SidecarUnchangedSinceLoad()) return ArchiveResult.Failed;
                if (loadedBytes != null) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath); // never overwrites: a file that appeared meanwhile makes this fail
                temp = null;
                entries = next;
                loadedBytes = bytes;
                State = LoadState.Loaded;
                return ArchiveResult.Archived;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is ArgumentException || exception is NotSupportedException
                || exception is PlatformNotSupportedException)
            {
                return ArchiveResult.Failed;
            }
            finally
            {
                if (temp != null)
                {
                    try { File.Delete(temp); }
                    catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException)
                    {
                        // An unpublished staging file is never read as history.
                    }
                }
                writerLock?.Dispose(); // releases the lock; the empty file itself stays for the next writer
            }
        }

        // One trip per receipt: an ID decides when both carry one; an ID never matches a legacy no-ID receipt; two
        // no-ID receipts are the same only if every recorded value matches (indistinguishable records collapse to one).
        internal static bool SameReceipt(ExpeditionJournalEntry a, ExpeditionJournalEntry b)
        {
            if (a == null || b == null) return false;
            bool aId = !string.IsNullOrEmpty(a.tripId), bId = !string.IsNullOrEmpty(b.tripId);
            if (aId || bId) return aId && bId && a.tripId == b.tripId;
            return a.schemaVersion == b.schemaVersion && a.route == b.route && a.outboundTrail == b.outboundTrail
                && a.returnTrail == b.returnTrail && a.distanceMeters.Equals(b.distanceMeters)
                && a.durationSeconds.Equals(b.durationSeconds) && a.checkpointsCompleted == b.checkpointsCompleted
                && a.checkpointsTotal == b.checkpointsTotal && a.walkedAscentCentimetres == b.walkedAscentCentimetres;
        }

        private static ExpeditionJournalEntry Clone(ExpeditionJournalEntry e) => new()
        {
            schemaVersion = e.schemaVersion, tripId = e.tripId, route = e.route, outboundTrail = e.outboundTrail,
            returnTrail = e.returnTrail, distanceMeters = e.distanceMeters, durationSeconds = e.durationSeconds,
            checkpointsCompleted = e.checkpointsCompleted, checkpointsTotal = e.checkpointsTotal,
            walkedAscentCentimetres = e.walkedAscentCentimetres
        };
    }
}
