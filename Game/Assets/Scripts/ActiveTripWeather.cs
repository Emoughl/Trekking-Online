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

        internal const string ReturnPlanKey = "plannedReturnTrail";
        internal const string TrailRationKey = "trailRation";
        internal const string TrailEnergyKey = "trailEnergy";
        internal const int AbsentTrailEnergy = -1;
        internal const string WalkedAscentKey = "walkedAscentMm";
        public static Keys ScanKeys(string payload) => ScanKeys(payload, out _, out _, out _);

        internal static Keys ScanKeys(string payload, out int returnPlan) => ScanKeys(payload, out returnPlan, out _, out _);

        internal static Keys ScanKeys(string payload, out int returnPlan, out bool hasTrailRation) =>
            ScanKeys(payload, out returnPlan, out hasTrailRation, out _);

        // trailEnergy: AbsentTrailEnergy when missing. Present but duplicate, quoted, signed, fractional, exponent,
        // leading-zero or > 10000 is Bad (the store reports Corrupt): unlike advice, a dropped reserve would be a gift.
        internal static Keys ScanKeys(string payload, out int returnPlan, out bool hasTrailRation, out int trailEnergyCenti)
        {
            returnPlan = 0;
            hasTrailRation = false;
            trailEnergyCenti = AbsentTrailEnergy;
            bool sawReturnPlan = false, sawTrailRation = false, rationToken = false;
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
                if (key == ReturnPlanKey)
                {
                    // Exactly one unquoted literal enum token. Every other valid JSON value is ignored advice.
                    char symbol = payload[start];
                    returnPlan = !sawReturnPlan && i - start == 1 && (symbol == '2' || symbol == '3') ? symbol - '0' : 0;
                    sawReturnPlan = true;
                }
                else if (key == TrailRationKey)
                {
                    // Only a single exact unquoted integer 1 can grant a ration. All other valid JSON is no stock.
                    rationToken = !sawTrailRation && i - start == 1 && payload[start] == '1';
                    sawTrailRation = true;
                }
                else if (key == TrailEnergyKey)
                {
                    if (trailEnergyCenti != AbsentTrailEnergy
                        || !TryReadCentiUnits(payload, start, i - start, out trailEnergyCenti)) return Keys.Bad;
                }
                int k = Array.IndexOf(KeyNames, key);
                if (k >= 0)
                {
                    if (++counts[k] > 1 || !IsNumber(payload.Substring(start, i - start), integer: k < 2)) return Keys.Bad;
                }
                SkipSpace(payload, ref i);
                if (i < n && payload[i] == ',')
                {
                    i++;
                    SkipSpace(payload, ref i);
                    if (i >= n || payload[i] == '}') return Keys.Bad;
                    continue;
                }
                if (i < n && payload[i] == '}') break;
                return Keys.Bad;
            }
            if (i != n - 1) return Keys.Bad;
            int present = 0;
            foreach (int c in counts) present += c;
            hasTrailRation = present == KeyNames.Length && rationToken;
            return present == 0 ? Keys.None : present == KeyNames.Length ? Keys.AllOnce : Keys.Bad;
        }

        // Walked-ascent continuity token, read after ScanKeys accepted the payload. Exactly one top-level unquoted
        // canonical integer 0..RoundTripAscent.MaxMillimetres, as the writer produces; missing, duplicate, quoted,
        // signed, fractional, exponent, leading-zero or out-of-range is AbsentWalkedAscent (unknown history).
        internal static int ScanWalkedAscent(string payload)
        {
            int found = ActiveTripSnapshot.AbsentWalkedAscent;
            bool seen = false;
            if (string.IsNullOrEmpty(payload) || payload[0] != '{') return ActiveTripSnapshot.AbsentWalkedAscent;
            int i = 1, n = payload.Length;
            while (true)
            {
                SkipSpace(payload, ref i);
                if (i >= n) return ActiveTripSnapshot.AbsentWalkedAscent;
                if (payload[i] == '}') break;
                if (!ReadString(payload, ref i, out string key)) return ActiveTripSnapshot.AbsentWalkedAscent;
                SkipSpace(payload, ref i);
                if (i >= n || payload[i++] != ':') return ActiveTripSnapshot.AbsentWalkedAscent;
                SkipSpace(payload, ref i);
                int start = i;
                if (!SkipValue(payload, ref i)) return ActiveTripSnapshot.AbsentWalkedAscent;
                if (key == WalkedAscentKey)
                {
                    if (seen) return ActiveTripSnapshot.AbsentWalkedAscent;
                    seen = true;
                    found = TryReadMillimetres(payload, start, i - start, out int value)
                        ? value : ActiveTripSnapshot.AbsentWalkedAscent;
                }
                SkipSpace(payload, ref i);
                if (i < n && payload[i] == ',') { i++; continue; }
                if (i < n && payload[i] == '}') break;
                return ActiveTripSnapshot.AbsentWalkedAscent;
            }
            return found;
        }

        private static bool TryReadMillimetres(string s, int start, int length, out int value)
        {
            value = ActiveTripSnapshot.AbsentWalkedAscent;
            if (length < 1 || length > 9 || (length > 1 && s[start] == '0')) return false;
            long parsed = 0;
            for (int k = start; k < start + length; k++)
            {
                char c = s[k];
                if (c < '0' || c > '9') return false;
                parsed = parsed * 10 + (c - '0');
            }
            if (parsed > RoundTripAscent.MaxMillimetres) return false;
            value = (int)parsed;
            return true;
        }

        // Canonical unquoted 0..10000 only, exactly as int.ToString(InvariantCulture) writes it. No allocation.
        private static bool TryReadCentiUnits(string s, int start, int length, out int value)
        {
            value = AbsentTrailEnergy;
            if (length < 1 || length > 5 || (length > 1 && s[start] == '0')) return false;
            int parsed = 0;
            for (int k = start; k < start + length; k++)
            {
                char c = s[k];
                if (c < '0' || c > '9') return false;
                parsed = parsed * 10 + (c - '0');
            }
            if (parsed > ActiveTripSnapshot.FullTrailEnergyCenti) return false;
            value = parsed;
            return true;
        }

        private static void SkipSpace(string s, ref int i)
        {
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t' || s[i] == '\n' || s[i] == '\r')) i++;
        }

        private static bool ReadString(string s, ref int i, out string value)
        {
            value = null;
            if (i >= s.Length || s[i] != '"') return false;
            int start = ++i;
            while (i < s.Length)
            {
                char c = s[i++];
                if (c == '"') { value = s.Substring(start, i - start - 1); return true; }
                if (c < ' ') return false;
                if (c != '\\') continue;
                if (i >= s.Length) return false;
                char escaped = s[i++];
                if (escaped != 'u')
                {
                    if ("\"\\/bfnrt".IndexOf(escaped) < 0) return false;
                    continue;
                }
                for (int n = 0; n < 4; n++)
                {
                    if (i >= s.Length) return false;
                    char h = s[i++];
                    if (!((h >= '0' && h <= '9') || (h >= 'a' && h <= 'f') || (h >= 'A' && h <= 'F'))) return false;
                }
            }
            return false;
        }

        // Check syntax even for ignored keys. The existing file-byte cap bounds this iterative container stack,
        // so neither deep syntactically valid values nor invalid closing delimiters need a recursion exception.
        private static bool SkipValue(string s, ref int i)
        {
            System.Collections.Generic.Stack<char> open = null;
            while (i < s.Length)
            {
                if (s[i] == '{' || s[i] == '[')
                {
                    char close = s[i++] == '{' ? '}' : ']';
                    (open ??= new System.Collections.Generic.Stack<char>()).Push(close);
                    SkipSpace(s, ref i);
                    if (i >= s.Length) return false;
                    if (s[i] == close) { i++; open.Pop(); }
                    else
                    {
                        if (close == '}' && !SkipProperty(s, ref i)) return false;
                        continue;
                    }
                }
                else if (!SkipScalar(s, ref i)) return false;

                // One value is complete: finish its containers or advance to a required next member.
                while (open != null && open.Count > 0)
                {
                    SkipSpace(s, ref i);
                    if (i >= s.Length) return false;
                    char close = open.Peek();
                    if (s[i] == close) { i++; open.Pop(); continue; }
                    if (s[i++] != ',') return false;
                    SkipSpace(s, ref i);
                    if (i >= s.Length || s[i] == close || (close == '}' && !SkipProperty(s, ref i))) return false;
                    break;
                }
                if (open == null || open.Count == 0) return true;
            }
            return false;
        }

        private static bool SkipProperty(string s, ref int i)
        {
            if (!ReadString(s, ref i, out _)) return false;
            SkipSpace(s, ref i);
            if (i >= s.Length || s[i++] != ':') return false;
            SkipSpace(s, ref i);
            return true;
        }

        private static bool SkipScalar(string s, ref int i)
        {
            if (s[i] == '"') return ReadString(s, ref i, out _);
            int start = i;
            while (i < s.Length && s[i] != ',' && s[i] != '}' && s[i] != ']' &&
                s[i] != ' ' && s[i] != '\t' && s[i] != '\n' && s[i] != '\r') i++;
            string token = s.Substring(start, i - start);
            return token == "true" || token == "false" || token == "null" || IsNumber(token, integer: false);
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
