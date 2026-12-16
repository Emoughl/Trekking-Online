using System;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Read-only observer of a real locomotion beat. No clock, listener, physics or gameplay state is owned here.
    public sealed class ValleyTrailFootfalls : MonoBehaviour
    {
        public enum Surface { None, Earth, Rock, Timber }
        private const float VoiceVolume = .26f;
        private AudioListener listener;
        private AudioSource voice;
        private readonly AudioClip[] clips = new AudioClip[4];
        private Collider terrainFloor, outboundDeck, returnDeck;
        private float[,,] paint;
        private Surface[] profiles;
        private Vector3 paintOrigin;
        private Vector2 inverseSize;
        private Func<Vector3, bool> authoredRainRock;
        private Func<double> exposedRain;

        public int ConfirmedFootfallCount { get; private set; }
        public int ScheduledFootfallCount { get; private set; }
        public Surface LastSurface { get; private set; }
        public Vector3 LastContact { get; private set; }
        public Collider LastSupport { get; private set; }
        public float LastPitch { get; private set; } = 1f;

        internal static ValleyTrailFootfalls Create(Transform owner, AudioListener sceneListener, Terrain terrain,
            TerrainCollider floor, Transform scenery, bool builtOutbound, bool builtReturn,
            float[,,] terrainPaint, Func<Vector3, bool> rainRock, Func<double> rain)
        {
            if (owner == null || sceneListener == null || terrain == null || floor == null || terrain.terrainData == null) return null;
            var node = new GameObject("ValleyTrail Footfalls");
            node.transform.SetParent(owner, false);
            var steps = node.AddComponent<ValleyTrailFootfalls>();
            steps.listener = sceneListener;
            steps.terrainFloor = floor;
            steps.outboundDeck = builtOutbound ? Deck(scenery, "Creek Footbridge/Deck Collider") : null;
            steps.returnDeck = builtReturn ? Deck(scenery, "Creek Return Footbridge/Deck Collider") : null;
            steps.authoredRainRock = rainRock;
            steps.exposedRain = rain;
            steps.CachePaint(terrain, terrainPaint);

            steps.voice = node.AddComponent<AudioSource>();
            steps.voice.playOnAwake = false;
            steps.voice.loop = false;
            steps.voice.volume = VoiceVolume;
            steps.voice.spatialBlend = .55f; // at the boot, but still audible to the same camera at third-person distance
            steps.voice.dopplerLevel = 0f;
            steps.voice.rolloffMode = AudioRolloffMode.Logarithmic;
            steps.voice.minDistance = 2.2f;
            steps.voice.maxDistance = 18f;
            for (int i = (int)Surface.Earth; i <= (int)Surface.Timber; i++)
            {
                var surface = (Surface)i;
                AudioClip clip = AudioClip.Create("ValleyTrail Boot " + surface, ValleyTrailFootfallPcm.SampleCount,
                    1, ValleyTrailFootfallPcm.SampleRate, false);
                if (clip != null && clip.SetData(ValleyTrailFootfallPcm.Make(surface), 0))
                    steps.clips[i] = clip;
                else if (clip != null) Destroy(clip);
            }
            return steps;
        }

        private static BoxCollider Deck(Transform scenery, string path)
        {
            Transform node = scenery != null ? scenery.Find(path) : null;
            return node != null && node.TryGetComponent(out BoxCollider box) && box.enabled && !box.isTrigger ? box : null;
        }

        private void CachePaint(Terrain terrain, float[,,] alphamaps)
        {
            if (alphamaps == null) return;
            TerrainLayer[] layers = terrain.terrainData.terrainLayers;
            Vector3 size = terrain.terrainData.size;
            if (layers == null || layers.Length != alphamaps.GetLength(2)
                || !float.IsFinite(size.x) || !float.IsFinite(size.z) || size.x <= 0f || size.z <= 0f) return;
            profiles = new Surface[layers.Length];
            for (int i = 0; i < profiles.Length; i++)
                profiles[i] = LayerSurface(layers[i] != null ? layers[i].name : null);
            paint = alphamaps;
            paintOrigin = terrain.transform.position;
            inverseSize = new Vector2(1f / size.x, 1f / size.z);
        }

        internal static Surface LayerSurface(string layerName) => layerName switch
        {
            "ValleyMeadow" or "DirectTrailDirt" or "GentleTrailGravel" => Surface.Earth,
            "ValleyRock" or "AlpineScree" => Surface.Rock,
            _ => Surface.None // no pretending snow, water or an unknown imported layer is dirt
        };

        internal static Surface PickDominant(float[,,] paint, Surface[] profiles, int x, int z)
        {
            int best = -1;
            float most = 0f;
            for (int i = 0; i < profiles.Length; i++)
            {
                float amount = paint[z, x, i];
                if (!float.IsFinite(amount) || amount < 0f || amount > 1f) return Surface.None;
                if (amount <= most) continue;
                most = amount;
                best = i;
            }
            return best < 0 ? Surface.None : profiles[best];
        }

        internal void Confirm(Vector3 sole)
        {
            if (!isActiveAndEnabled) return;
            if (!Physics.Raycast(sole + Vector3.up * .35f, Vector3.down, out RaycastHit hit, .71f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.normal.y < .7071f
                || hit.point.y > sole.y + .12f) return; // refuse something above the walker instead of its floor
            Surface surface = SupportSurface(hit.collider, hit.point);
            if (surface == Surface.None) return;

            ConfirmedFootfallCount++;
            LastSurface = surface;
            LastContact = hit.point;
            LastSupport = hit.collider;
            bool rainRock = surface == Surface.Rock && authoredRainRock != null && authoredRainRock(hit.point);
            LastPitch = RockPitch(rainRock ? exposedRain?.Invoke() ?? 0d : 0d);
            AudioClip clip = clips[(int)surface];
            if (listener == null || !listener.isActiveAndEnabled || AudioListener.pause
                || voice == null || !voice.isActiveAndEnabled || voice.isPlaying || clip == null) return;

            voice.transform.position = hit.point + Vector3.up * .05f;
            voice.clip = clip;
            voice.pitch = LastPitch;
            voice.Play();
            ScheduledFootfallCount++;
        }

        private Surface SupportSurface(Collider support, Vector3 point)
        {
            // Classify by the actual scene collider under the sole, not a GPS guide, its AABB or XY overlap.
            if (support == outboundDeck || support == returnDeck) return Surface.Timber;
            if (support != terrainFloor || paint == null || ValleyTrailLayout.IsSubmergedCreekSupport(point)
                || (ValleyTrailLayout.TarnRadius01(point.x, point.z) < 1.2f && point.y <= ValleyTrailLayout.TarnLevel + .05f))
                return Surface.None;
            float u = (point.x - paintOrigin.x) * inverseSize.x;
            float v = (point.z - paintOrigin.z) * inverseSize.y;
            if (!(u >= 0f && v >= 0f && u < 1f && v < 1f)) return Surface.None;
            return PickDominant(paint, profiles, (int)(u * paint.GetLength(1)), (int)(v * paint.GetLength(0)));
        }

        internal static float RockPitch(double exposedIntensity) =>
            exposedIntensity > 0d && exposedIntensity <= 1d ? 1f - .14f * (float)exposedIntensity : 1f;

        internal void Stop()
        {
            if (voice != null) voice.Stop();
        }

        private void OnDisable() => Stop();

        private void OnDestroy()
        {
            foreach (AudioClip clip in clips)
                if (clip != null) Destroy(clip);
        }
    }

    // Original compact mono synthesis, no runtime downloads or engine random state.
    internal static class ValleyTrailFootfallPcm
    {
        internal const int SampleRate = 24000;
        internal const int SampleCount = 3600;
        internal const float Peak = .21f;

        internal static float[] Make(ValleyTrailFootfalls.Surface surface)
        {
            var data = new float[SampleCount];
            uint random = 0xc21a135bu + (uint)surface * 17u;
            double low = 0d, grains = 0d, peak = 0d;
            for (int i = 0; i < data.Length; i++)
            {
                double t = i / (double)SampleRate;
                random ^= random << 13;
                random ^= random >> 17;
                random ^= random << 5;
                double n = (random >> 8) / 8388608d - 1d;
                low += .065d * (n - low);
                grains += .32d * (n - grains);
                double value = surface switch
                {
                    ValleyTrailFootfalls.Surface.Earth =>
                        .72d * NoiseBurst(low + .13d * grains, t, .002d, .027d, 49d)
                        + .28d * Ring(t, 76d, 74d) + .14d * NoiseBurst(low, t, .022d, .035d, 51d),
                    ValleyTrailFootfalls.Surface.Rock =>
                        1.08d * NoiseBurst(grains - low, t, .0008d, .012d, 142d)
                        + .30d * NoiseBurst(n - grains, t, .017d, .012d, 131d)
                        + .23d * Ring(t, 161d, 107d) + .10d * Ring(t, 476d, 111d),
                    ValleyTrailFootfalls.Surface.Timber =>
                        .34d * NoiseBurst(grains - .45d * low, t, .001d, .013d, 111d)
                        + .53d * Ring(t, 119d, 45d) + .24d * Ring(t, 183d, 57d)
                        + .11d * Ring(t, 318d, 76d) + .13d * Ring(t - .021d, 147d, 61d),
                    _ => 0d
                };
                double env = Smooth(t / .0017d) * Smooth((data.Length - 1 - i) / 540d);
                data[i] = (float)(env * value);
                peak = Math.Max(peak, Math.Abs(data[i]));
            }

            float gain = peak > 0d ? (float)(Peak / peak) : 0f;
            for (int i = 0; i < data.Length; i++)
                data[i] *= gain;
            return data;
        }

        private static double Ring(double time, double hertz, double damping) => time < 0d ? 0d
            : Math.Sin(2d * Math.PI * hertz * time) * Math.Exp(-damping * time);

        private static double NoiseBurst(double signal, double time, double delay, double attack, double damping)
        {
            double shifted = time - delay;
            return shifted > 0d ? signal * Smooth(shifted / attack) * Math.Exp(-damping * shifted) : 0d;
        }

        private static double Smooth(double t)
        {
            t = Math.Min(1d, Math.Max(0d, t));
            return t * t * (3d - 2d * t);
        }
    }
}
