using System;
using System.Globalization;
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

        internal const int LegacySchemaVersion = 1;
        internal const int SurveySchemaVersion = 2;
        // Schema 3 adds the optional weather block (ActiveTripWeather). Schema 1/2 files stay readable and unchanged.
        public const int SchemaVersion = 3;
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
            if (!ActiveTripSnapshot.IsValid(snapshot) || !snapshot.HasValidSurvey() || !IsWritableWeather(snapshot.WeatherKind)
                || !snapshot.HasWritableReturnPlan)
                return WriteState.InvalidSnapshot;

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
                // Optional advisory token inside the existing v3 checksum, not a new schema or separate file.
                if (ActiveTripSnapshot.IsExplicitReturnPlan(snapshot.plannedReturnTrail))
                {
                    char value = snapshot.plannedReturnTrail == TripTrail.Direct ? '2' : '3';
                    payload = payload.Substring(0, payload.Length - 1) + ",\"" + ActiveTripWeather.ReturnPlanKey + "\":" + value + "}";
                }
                if (snapshot.hasTrailRation)
                    payload = payload.Substring(0, payload.Length - 1) + ",\"" + ActiveTripWeather.TrailRationKey + "\":1}";
                // Reserve as an exact integer token; IsValid above already bounded it to 0..10000. Hashed below.
                payload = payload.Substring(0, payload.Length - 1) + ",\"" + ActiveTripWeather.TrailEnergyKey + "\":"
                    + snapshot.trailEnergyCenti.ToString(CultureInfo.InvariantCulture) + "}";
                // Optional walked-ascent total, also inside the hash. Omitted when unknown, so absence keeps meaning unknown.
                if (snapshot.walkedAscentMillimetres >= 0 && snapshot.walkedAscentMillimetres <= RoundTripAscent.MaxMillimetres)
                    payload = payload.Substring(0, payload.Length - 1) + ",\"" + ActiveTripWeather.WalkedAscentKey + "\":"
                        + snapshot.walkedAscentMillimetres.ToString(CultureInfo.InvariantCulture) + "}";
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

        // VT-01 is a single paid job per local profile. The immutable v2 record IS the completion,
        // the receipt and the entire credit balance in this prototype; there is no second wallet write.
        // Existing per-acceptance v1 reports remain read-only and never acquire a wage.
        private const int SurveyWageVersion = 2;
        private const int MaxSurveyWage = 9999;
        private const string SurveyWageFileName = "vt01-wage.json";

        internal readonly struct SurveyReceipt
        {
            public readonly string InstanceId;
            public readonly double ObservedSeconds;
            public readonly int Wage;
            public SurveyReceipt(string instanceId, double observedSeconds, int wage)
            {
                InstanceId = instanceId;
                ObservedSeconds = observedSeconds;
                Wage = wage;
            }
            public string ShortCode => InstanceId.Substring(0, 8);
        }

        [Serializable]
        private class SurveyReport
        {
            public int version;
            public string instanceId;
            public string mission;
            public string sign;
            public string condition;
            public string observer;
            public double seconds = double.NaN;
        }

        [Serializable]
        private sealed class PaidSurveyReport : SurveyReport
        {
            public string receiptId;
            public int wage;
        }

        private static string WageReceiptId(string id) => PrototypeTrailSurvey.MissionId + "-" + id;
        private string SurveyWagePath => Path.Combine(directory, SurveyWageFileName);

        internal bool TryReadSurveyWage(out SurveyReceipt? result) =>
            TryReadSurveyReceipt(SurveyWagePath, expectedId: null, out result);

        internal bool TryReadLegacySurveyReport(string id, out SurveyReceipt? result)
        {
            result = null;
            return ActiveTripSnapshot.IsTripId(id)
                && TryReadSurveyReceipt(Path.Combine(directory, $"vt01-reported-{id}.json"), id, out result);
        }

        // Only equal-to-our-writer canonical bytes are accepted. Unknown schema, damaged or inaccessible files
        // are not treated as absent. In particular, no fallback can silently recreate an ambiguous wage.
        private static bool TryReadSurveyReceipt(string path, string expectedId, out SurveyReceipt? result)
        {
            result = null;
            try
            {
                using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
                long count = input.Length;
                if (count <= 0 || count > 2048) return false;
                using var reader = new StreamReader(input, Utf8, detectEncodingFromByteOrderMarks: false);
                string json = reader.ReadToEnd();
                if (!IsJsonObject(json)) return false;

                bool paid = expectedId == null;
                SurveyReport report = paid ? new PaidSurveyReport() : new SurveyReport();
                JsonUtility.FromJsonOverwrite(json, report);
                if (report.version != (paid ? SurveyWageVersion : ReceiptVersion)
                    || !ActiveTripSnapshot.IsTripId(report.instanceId) || (!paid && report.instanceId != expectedId)
                    || report.mission != PrototypeTrailSurvey.MissionId || json != JsonUtility.ToJson(report)
                    || !ActiveTripSnapshot.HasValidSurveyEvidence(report.sign, report.condition, report.observer, report.seconds))
                    return false;
                int wage = 0;
                if (report is PaidSurveyReport payment)
                {
                    if (payment.receiptId != WageReceiptId(payment.instanceId) || payment.wage < 1
                        || payment.wage > MaxSurveyWage) return false;
                    wage = payment.wage;
                }
                result = new SurveyReceipt(report.instanceId, report.seconds, wage);
                return true;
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

        internal bool TryPublishSurveyWage(string id, PrototypeTrailSurvey.SurveyRecord record,
            out SurveyReceipt result, out bool published)
        {
            result = default;
            published = false;
            int wage = PrototypeTrailSurvey.ExpectedWage;
            if (!ActiveTripSnapshot.IsTripId(id) || wage < 1 || wage > MaxSurveyWage
                || !ActiveTripSnapshot.HasValidSurveyEvidence(record.SignId, record.Condition, record.ObserverId, record.WorldSeconds))
                return false;

            string temp = null;
            try
            {
                Directory.CreateDirectory(directory);
                // An exclusive sibling is used by cooperating writers; the receipt itself never changes.
                using var writer = new FileStream(SurveyWagePath + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                if (!TryReadSurveyWage(out SurveyReceipt? priorWage)
                    || !TryReadLegacySurveyReport(id, out SurveyReceipt? historical)) return false;
                if ((historical ?? priorWage) is SurveyReceipt existing)
                {
                    // A paid receipt from another acceptance represents an already-settled one-time job.
                    if (existing.InstanceId == id && existing.ObservedSeconds != record.WorldSeconds) return false;
                    result = existing;
                    return true;
                }

                var report = new PaidSurveyReport
                {
                    version = SurveyWageVersion, instanceId = id, mission = PrototypeTrailSurvey.MissionId,
                    sign = record.SignId, condition = record.Condition, observer = record.ObserverId, seconds = record.WorldSeconds,
                    receiptId = WageReceiptId(id), wage = wage
                };
                string candidate = Path.Combine(directory, $".vt01-wage-{Guid.NewGuid():N}.tmp");
                using (var output = new FileStream(candidate, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    temp = candidate;
                    byte[] bytes = Utf8.GetBytes(JsonUtility.ToJson(report));
                    output.Write(bytes, 0, bytes.Length);
                    output.Flush(flushToDisk: true);
                }
                if (!TryReadSurveyReceipt(temp, expectedId: null, out SurveyReceipt? verified) || !verified.HasValue)
                    return false;

                // First publication only, atomically under the lock. No separate save or balance update.
                File.Move(temp, SurveyWagePath);
                temp = null;
                result = verified.Value;
                published = true;
                return true;
            }
            catch (Exception ex) when (IsFileError(ex))
            {
                return false; // F6 is retryable. An already-published receipt is read instead of incremented.
            }
            finally
            {
                if (temp != null)
                {
                    try { File.Delete(temp); }
                    catch (Exception ex) when (IsFileError(ex)) { /* not a published receipt */ }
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
                if (header.schemaVersion != LegacySchemaVersion && header.schemaVersion != SurveySchemaVersion
                    && header.schemaVersion != SchemaVersion)
                    return new ReadResult(ReadState.UnsupportedVersion, detectedVersion: header.schemaVersion);

                Envelope envelope = JsonUtility.FromJson<Envelope>(json);
                // Both formats use a canonical compact outer object, written by this store. Reject duplicate/unknown
                // wrapper fields or trailing objects rather than accepting a forgiving partial JSON parse.
                if (envelope == null || !IsJsonObject(envelope.payload) || envelope.sha256 != Hash(envelope.payload)
                    || json != JsonUtility.ToJson(envelope))
                    return new ReadResult(ReadState.Corrupt);

                // Weather keys by schema: none before 3; all four exactly once, well-typed, in 3.
                ActiveTripWeather.Keys weatherKeys = ActiveTripWeather.ScanKeys(envelope.payload, out int returnPlan,
                    out bool hasTrailRation, out int trailEnergyCenti);
                if (weatherKeys == ActiveTripWeather.Keys.Bad
                    || weatherKeys != (header.schemaVersion < SchemaVersion ? ActiveTripWeather.Keys.None : ActiveTripWeather.Keys.AllOnce))
                    return new ReadResult(ReadState.Corrupt);
                // The reserve did not exist before schema 3: present in an older file is tampering, like weather.
                if (header.schemaVersion < SchemaVersion && trailEnergyCenti != ActiveTripWeather.AbsentTrailEnergy)
                    return new ReadResult(ReadState.Corrupt);

                // FromJsonOverwrite retains deliberately invalid sentinels for missing fields. FromJson by itself
                // would supply zeros and make omitted fields like empty bottle and heading look legitimate.
                var snapshot = new ActiveTripSnapshot();
                JsonUtility.FromJsonOverwrite(envelope.payload, snapshot);
                if (!ActiveTripSnapshot.IsValid(snapshot)) return new ReadResult(ReadState.Corrupt);
                if (header.schemaVersion == LegacySchemaVersion)
                {
                    if (snapshot.surveyStage != 0 || !snapshot.HasNoSurveyData) return new ReadResult(ReadState.Corrupt);
                    snapshot.surveyStage = TripSurveyStage.None; // legacy files remain byte-identical until explicit F5
                }
                if (!snapshot.HasValidSurvey()) return new ReadResult(ReadState.Corrupt);
                ActiveTripWeather.Kind weather = snapshot.WeatherKind;
                // Weather did not exist before schema 3: any weather field in an older file is tampering, not data.
                if (header.schemaVersion < SchemaVersion && weather != ActiveTripWeather.Kind.Absent)
                    return new ReadResult(ReadState.Corrupt);
                // A newer weather block is reported like a newer file: no fallback to an older backup.
                if (weather == ActiveTripWeather.Kind.Unsupported)
                    return new ReadResult(ReadState.UnsupportedVersion, detectedVersion: header.schemaVersion);
                if (weather == ActiveTripWeather.Kind.Malformed) return new ReadResult(ReadState.Corrupt);
                // The optional field is trusted only in a real returning leg. Missing, duplicate, mistyped,
                // unknown or premature advice must never make the known, intact trip unavailable.
                if (header.schemaVersion == SchemaVersion && snapshot.checkpointsCompleted == 2
                    && ActiveTripSnapshot.IsExplicitReturnPlan((TripTrail)returnPlan))
                    snapshot.plannedReturnTrail = (TripTrail)returnPlan;
                // A legacy or previously spent slot stays empty. We never grant a new-expedition ration on Continue.
                snapshot.hasTrailRation = header.schemaVersion == SchemaVersion && hasTrailRation;
                // Absent on an intact file (any schema) is a full reserve; the file itself is never rewritten here.
                snapshot.trailEnergyCenti = trailEnergyCenti == ActiveTripWeather.AbsentTrailEnergy
                    ? ActiveTripSnapshot.FullTrailEnergyCenti : trailEnergyCenti;
                // Advisory like the return plan: trusted only in schema 3; anything but one canonical in-range token is
                // unknown history (omitted receipt), never Corrupt and never a zero.
                snapshot.walkedAscentMillimetres = header.schemaVersion == SchemaVersion
                    ? ActiveTripWeather.ScanWalkedAscent(envelope.payload) : ActiveTripSnapshot.AbsentWalkedAscent;
                return new ReadResult(ReadState.Loaded, snapshot, header.schemaVersion);
            }
            catch (ArgumentException)
            {
                return new ReadResult(ReadState.Corrupt); // invalid UTF-8 / malformed JSON
            }
        }

        private static bool IsWritableWeather(ActiveTripWeather.Kind kind) =>
            kind == ActiveTripWeather.Kind.Absent || kind == ActiveTripWeather.Kind.Valid;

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
