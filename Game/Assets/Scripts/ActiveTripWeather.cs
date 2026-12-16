using System;

namespace TrekkingOnline.Prototype
{
    // Schema 3 of the active-trip slot: the one-shower ValleyTrail weather (ValleyRainModel.Snapshot) as four flat
    // fields. Plain C#, no Unity types. "Absent" (all four at their -1 sentinels) means the weather was not recorded:
    // every schema 1/2 file, or a scene without weather. It is never read as "no rain happened".
    public static class ActiveTripWeather
    {
        public enum Kind { Absent, Valid, Malformed, Unsupported }

        // Which weather keys the raw payload carries. JsonUtility cannot tell a missing key from a written -1, so the
        // store checks the text: schema 1/2 must carry none; schema 3 must carry all four, once each, as plain numbers
        // (ints for version/phase). Absent in schema 3 is only the explicit all-four -1 form our writer produces.
        public enum Keys { None, AllOnce, Bad }

        public static readonly string[] KeyNames =
            { "weatherVersion", "weatherPhase", "weatherRainElapsedSeconds", "weatherOuterWetness" };

        public static Keys ScanKeys(string payload)
        {
            if (string.IsNullOrEmpty(payload) || payload[0] != '{') return Keys.Bad;
            var counts = new int[KeyNames.Length];
            int i = 1, n = payload.Length;
            while (true)
            {
                SkipSpace(payload, ref i);
                if (i < n && payload[i] == '}') break;
                // Our writer never escapes key names; an escaped key could decode to a weather field unseen here.
                if (!ReadString(payload, ref i, out string key) || key.IndexOf('\\') >= 0) return Keys.Bad;
                SkipSpace(payload, ref i);
                if (i >= n || payload[i++] != ':') return Keys.Bad;
                SkipSpace(payload, ref i);
                int start = i;
                if (!SkipValue(payload, ref i)) return Keys.Bad;
                int k = Array.IndexOf(KeyNames, key);
                if (k >= 0)
                {
                    if (++counts[k] > 1 || !IsNumber(payload.Substring(start, i - start), integer: k < 2)) return Keys.Bad;
                }
                SkipSpace(payload, ref i);
                if (i < n && payload[i] == ',') { i++; continue; }
                if (i < n && payload[i] == '}') break;
                return Keys.Bad;
            }
            if (i != n - 1) return Keys.Bad;
            int present = 0;
            foreach (int c in counts) present += c;
            return present == 0 ? Keys.None : present == KeyNames.Length ? Keys.AllOnce : Keys.Bad;
        }

        private static void SkipSpace(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r')) i++;
        }

        private static bool ReadString(string s, ref int i, out string value)
        {
            value = null;
            if (i >= s.Length || s[i] != '"') return false;
            var sb = new System.Text.StringBuilder();
            for (i++; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '"') { i++; value = sb.ToString(); return true; }
                if (c == '\\')
                {
                    if (++i >= s.Length) return false;
                    sb.Append('\\').Append(s[i]); // escaped text never equals a plain weather key name
                    continue;
                }
                sb.Append(c);
            }
            return false;
        }

        // Skips one JSON value (string, number/literal, or nested object/array) at the current position.
        private static bool SkipValue(string s, ref int i)
        {
            if (i >= s.Length) return false;
            if (s[i] == '"') return ReadString(s, ref i, out _);
            if (s[i] == '{' || s[i] == '[')
            {
                int depth = 0;
                while (i < s.Length)
                {
                    char c = s[i];
                    if (c == '"') { if (!ReadString(s, ref i, out _)) return false; continue; }
                    if (c == '{' || c == '[') depth++;
                    else if (c == '}' || c == ']') { if (--depth == 0) { i++; return true; } }
                    i++;
                }
                return false;
            }
            int start = i;
            while (i < s.Length && s[i] != ',' && s[i] != '}' && s[i] != ' ' && s[i] != '\t' && s[i] != '\n' && s[i] != '\r') i++;
            return i > start;
        }

        // JSON number grammar only: no quotes, NaN/Infinity, booleans or hex.
        private static bool IsNumber(string t, bool integer)
        {
            int i = 0;
            if (i < t.Length && t[i] == '-') i++;
            int digits = i;
            while (i < t.Length && char.IsDigit(t[i]) && t[i] < 128) i++;
            if (i == digits || (t[digits] == '0' && i - digits > 1)) return false;
            if (integer) return i == t.Length;
            if (i < t.Length && t[i] == '.')
            {
                int frac = ++i;
                while (i < t.Length && t[i] >= '0' && t[i] <= '9') i++;
                if (i == frac) return false;
            }
            if (i < t.Length && (t[i] == 'e' || t[i] == 'E'))
            {
                i++;
                if (i < t.Length && (t[i] == '+' || t[i] == '-')) i++;
                int exp = i;
                while (i < t.Length && t[i] >= '0' && t[i] <= '9') i++;
                if (i == exp) return false;
            }
            return i == t.Length;
        }

        // Finite sentinels: impossible as real values (version >= 1, phase 0..2, elapsed/wetness >= 0) and safe to
        // round-trip through JsonUtility without NaN text.
        public const int AbsentInt = -1;
        public const double AbsentDouble = -1d;

        public static bool IsAbsent(int version, int phase, double elapsed, double wetness) =>
            version == AbsentInt && phase == AbsentInt && elapsed == AbsentDouble && wetness == AbsentDouble;

        public static Kind Classify(int version, int phase, double elapsed, double wetness)
        {
            if (IsAbsent(version, phase, elapsed, wetness)) return Kind.Absent;
            // Written by a newer build: never guess, never fall back to an older copy (the store reports it).
            if (version > ValleyRainModel.SnapshotVersion) return Kind.Unsupported;
            ValleyRainModel.Snapshot s = ToModel(version, phase, elapsed, wetness);
            if (!ValleyRainModel.IsValid(s)) return Kind.Malformed;
            // The model only leaves BeforeRain dry (a reset or a dry trip); a wet layer before the shower is fabricated.
            if (s.phase == (int)ValleyRainModel.Phase.BeforeRain && s.outerWetness01 != 0d) return Kind.Malformed;
            return Kind.Valid;
        }

        public static ValleyRainModel.Snapshot ToModel(int version, int phase, double elapsed, double wetness) => new()
        {
            version = version,
            phase = phase,
            rainElapsedWorldSeconds = elapsed,
            outerWetness01 = wetness
        };
    }
}
