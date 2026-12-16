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
}
