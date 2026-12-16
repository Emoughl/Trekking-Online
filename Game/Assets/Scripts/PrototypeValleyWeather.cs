using System;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // Runs ValleyRainModel in the ValleyTrail scene. Added by ValleyTrailCourse.
    // - Trigger: the first time on a hike that the hiker is within TriggerRadius of the resolved junction while the
    //   trip is under way, the single shower starts. Same place every hike, either direction, whichever branch the
    //   hiker later takes (no route is chosen or forced). It does not read VT-01: accepted, skipped or none.
    // - Shelter: decided by the course from real roofed geometry (ValleyTrailCourse.IsCoveredFromRain): standing under
    //   the Trailhead Shelter roof, or seated (E) inside the camp tent (ridge 1.16 m, so standing there is not covered).
    //   Null: no roofed place in this scene.
    // - Time: weather advances by World Clock deltas. A backwards or oversize clock jump (restore, edit) is skipped,
    //   never applied as weather time.
    // - The active trip saves weather as usual. The optional outer rain shell is strictly session-only.
    public sealed class PrototypeValleyWeather : MonoBehaviour
    {
        public const float TriggerRadius = 14f;
        public const float TriggerHeight = 8f;

        // Optional local rain: a bounded particle box over the camera. Off when the flag is off or no usable shader.
        public const int MaxRainParticles = 600;
        private const float RainRatePerSecond = 520f;
        private const float RainBoxSize = 22f;
        private const float RainBoxHeight = 9f;
        private const float RainFallSpeed = 9.5f;

        public ValleyRainModel Model { get; } = new();

        private PrototypeWalker walker;
        private PrototypeRoute route;
        private PrototypeSurvival survival;
        private PrototypeWorldClock worldClock;
        // (position, seated) -> physically covered from rain.
        private Func<Vector3, bool, bool> shelterArea;
        private string rainStartNotice = "Trời đổ mưa.";
        private Vector3 junction;
        private Transform viewTransform;
        private bool initialized;
        private ValleyRainShellVisual rainShell;
        // Optional: without the GPS watch (relative elevation) the cold-exposure warning is off and has no effect.
        private PrototypeGpsWatch coldExposureGps;

        public bool RainShellAvailable => initialized && isActiveAndEnabled && rainShell != null && rainShell.HasFittingMesh;
        // The fitted renderer alone carries state. Normal first-person hides the whole hiker, not the equipment choice.
        public bool IsRainShellWorn => RainShellAvailable && rainShell.IsInstalledWorn;
        internal void FitRainShell(PrototypeHikerVisual hiker) => rainShell = ValleyRainShellVisual.TryCreate(hiker);

        internal bool TryToggleRainShell() => RainShellAvailable && rainShell.SetWorn(!IsRainShellWorn);
        private void StowRainShell()
        {
            if (rainShell != null) rainShell.SetWorn(false);
        }

        private void OnDisable()
        {
            StowRainShell();
            ColdExposure.Reset();
        }

        // Session-only cold-and-wet warning (ValleyColdExposure). Advanced only by the weather's own accepted clock step,
        // after wetness; never saved. Reset on R, accepted F9 (legacy included) and disable.
        public ValleyColdExposure ColdExposure { get; } = new();
        public bool ColdExposureWarning => coldExposureGps != null && ColdExposure.Warning;
        internal void SetColdExposureGps(PrototypeGpsWatch gps) => coldExposureGps = gps;

        private double lastWorldSeconds = double.NaN;
        private ValleyRainModel.Phase lastPhase;
        private bool lastSheltered;

        private ParticleSystem rain;
        private ParticleSystem.EmissionModule rainEmission;
        private Material rainMaterial;

        private int lastWetnessBand;
        private static readonly string[] RowSuffixes =
        {
            " · " + ValleyRainModel.WeatherLabel(ValleyRainModel.Phase.BeforeRain),
            " · " + ValleyRainModel.WeatherLabel(ValleyRainModel.Phase.Raining),
            " · " + ValleyRainModel.WeatherLabel(ValleyRainModel.Phase.RainOver)
        };

        public bool IsSheltered { get; private set; }
        // False after continuing a trip saved without weather (schema 1/2): current weather is real, history unknown.
        public bool HistoryKnown { get; private set; } = true;
        public bool RainParticlesActive => rain != null;
        // 0..1 outer-layer wetness, drawn as the thin bar in the clock row. 0 also when dry by display threshold.
        public float OuterWetnessForDisplay =>
            Model.OuterWetness01 < ValleyRainModel.DryThreshold ? 0f : (float)Model.OuterWetness01;

        // Text appended to the clock row (" · Mưa"). One cached string per phase: no per-frame allocation. Wetness is
        // not text here (it does not fit the row at 720p / large HUD); it is the row's fill bar plus notices.
        public string RowSuffix => RowSuffixes[(int)Model.CurrentPhase];

        public void Initialize(PrototypeWalker player, PrototypeRoute journey, PrototypeSurvival body,
            PrototypeWorldClock clock, Vector3 junctionCenter, Func<Vector3, bool, bool> isCovered,
            string shelterHint, Transform view, bool rainParticles)
        {
            walker = player;
            route = journey;
            survival = body;
            worldClock = clock;
            junction = junctionCenter;
            shelterArea = isCovered;
            if (!string.IsNullOrEmpty(shelterHint)) rainStartNotice = "Trời đổ mưa. " + shelterHint;
            viewTransform = view;
            Model.ResetForNewHike();
            lastPhase = Model.CurrentPhase;
            if (walker != null) walker.Respawned += HandleRespawned;
            // Any committed reset/accepted restore, even one whose weather snapshot is then refused.
            if (survival != null) survival.ExpeditionRepositioned += ColdExposure.Reset;
            if (rainParticles && viewTransform != null) CreateRainParticles();
            initialized = walker != null && route != null && worldClock != null;
        }

        private void OnDestroy()
        {
            if (walker != null) walker.Respawned -= HandleRespawned;
            if (survival != null) survival.ExpeditionRepositioned -= ColdExposure.Reset;
            if (rainMaterial != null) Destroy(rainMaterial);
        }

        // R: a new hike. Dry layer, the shower is available again at the junction.
        private void HandleRespawned()
        {
            StowRainShell();
            HistoryKnown = true;
            Model.ResetForNewHike();
            lastPhase = Model.CurrentPhase;
            lastWetnessBand = 0;
            lastSheltered = IsSheltered = false;
            ColdExposure.Reset();
            if (rain != null) rain.Clear();
        }

        // F5 records weather only; accepted F9 restores it and always stows this session's shell.
        public ValleyRainModel.Snapshot Capture() => Model.Capture();

        public bool TryRestore(ValleyRainModel.Snapshot snapshot)
        {
            if (!Model.TryRestore(snapshot)) return false;
            AfterRestore(historyKnown: true);
            return true;
        }

        // Continuing a trip saved before weather existed: dry and not raining now, shower not marked as fired (it could
        // not have fired then). Nothing is invented about the earlier part of the hike; HistoryKnown reports that.
        public void RestoreUnknownHistory()
        {
            Model.ResetForNewHike();
            AfterRestore(historyKnown: false);
        }

        // No transition notices for the restored state (no replayed "rain starts"/"stopped"/band), no offline time.
        private void AfterRestore(bool historyKnown)
        {
            StowRainShell();
            HistoryKnown = historyKnown;
            lastPhase = Model.CurrentPhase;
            lastWetnessBand = ValleyRainModel.WetnessBand(Model.OuterWetness01);
            // Seeded from the restored pose and rest state (both applied before weather), so a hiker restored under
            // the roof or seated in the tent gets no spurious "đang trú mưa" notice on the first frame.
            lastSheltered = IsSheltered = initialized && IsCoveredNow();
            ColdExposure.Reset();
            if (rain != null && !Model.IsRaining) rain.Clear();
            ResyncClock();
        }

        private bool IsCoveredNow() =>
            shelterArea != null && walker != null && shelterArea(walker.transform.position, survival != null && survival.IsResting);

        public void ResyncClock() => lastWorldSeconds = worldClock != null ? worldClock.Clock.TotalWorldSeconds : double.NaN;

        private void Update()
        {
            if (!initialized) return;

            double now = worldClock.Clock.TotalWorldSeconds;
            double step = double.IsNaN(lastWorldSeconds) ? 0d : now - lastWorldSeconds;
            lastWorldSeconds = now;

            Vector3 p = walker.transform.position;
            if (!Model.RainUsedThisHike && route.HasActiveTrip && IsNearJunction(p) && Model.TryStartRain())
            {
                Notice(rainStartNotice);
            }

            IsSheltered = IsCoveredNow();
            ValleyRainModel.Exposure exposure = IsSheltered ? ValleyRainModel.Exposure.Sheltered : ValleyRainModel.Exposure.Exposed;
            // Refused steps (clock restored backwards, or a jump larger than one frame can produce) change nothing.
            double previousWetness = Model.OuterWetness01;
            if (step > 0d && Model.Advance(step, exposure, IsRainShellWorn))
                AdvanceColdExposure(step, now - step, previousWetness);

            if (Model.CurrentPhase != lastPhase)
            {
                if (Model.CurrentPhase == ValleyRainModel.Phase.RainOver)
                {
                    Notice(Model.OuterWetness01 >= ValleyRainModel.DryThreshold ? "Tạnh mưa. Áo ngoài sẽ khô dần." : "Tạnh mưa.");
                }
                lastPhase = Model.CurrentPhase;
            }
            if (IsSheltered != lastSheltered)
            {
                if (Model.IsRaining)
                {
                    Notice(IsSheltered ? "Đang trú mưa: áo không ướt thêm, chưa khô ngay." : "Không còn trú mưa, áo lại ướt thêm.");
                }
                lastSheltered = IsSheltered;
            }
            int band = ValleyRainModel.WetnessBand(Model.OuterWetness01);
            if (band != lastWetnessBand)
            {
                Notice(band == 0 ? "Áo ngoài đã khô." : "Áo ngoài: " + ValleyRainModel.WetnessLabel(Model.OuterWetness01) + ".");
                lastWetnessBand = band;
            }

            UpdateRainParticles();
        }

        // One accepted weather step. Credit exposure only when the start and end agree: a large developer-clock
        // step across the wet/cold threshold must not retroactively count the prior dry/warm/covered segment.
        private void AdvanceColdExposure(double step, double startWorldSeconds, double startWetness)
        {
            if (coldExposureGps == null) return;
            float elevation = coldExposureGps.SampleRelativeElevationMeters();
            if (!ValleyAirTemperature.TryEstimateCelsius(worldClock.Clock.MinuteOfDay, elevation, out double airCelsius)) return;
            double wetness = Model.OuterWetness01;
            if (!IsSheltered && airCelsius <= ValleyColdExposure.ColdAtOrBelowCelsius && wetness >= ValleyColdExposure.WetAtOrAbove)
            {
                int startMinute = (int)((Math.Max(0d, startWorldSeconds + WorldClock.BoundaryToleranceSeconds)
                    % WorldClock.SecondsPerDay) / 60d);
                if (lastSheltered || startWetness < ValleyColdExposure.WetAtOrAbove
                    || !ValleyAirTemperature.TryEstimateCelsius(startMinute, elevation, out double beforeAir)
                    || beforeAir > ValleyColdExposure.ColdAtOrBelowCelsius) return;
            }
            ColdExposure.Advance(step, IsSheltered, airCelsius, wetness);
        }

        internal bool IsNearJunction(Vector3 p)
        {
            float dx = p.x - junction.x, dz = p.z - junction.z;
            return dx * dx + dz * dz <= TriggerRadius * TriggerRadius && Mathf.Abs(p.y - junction.y) <= TriggerHeight;
        }

        private void Notice(string text)
        {
            if (survival != null) survival.ShowHudNotice(text);
        }

        // ---- Optional particles ----

        private void CreateRainParticles()
        {
            // URP particle shader first, then the always-included Sprites/Default; with neither, no particles.
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogWarning("Valley weather: no particle shader available; rain particles are off.");
                return;
            }
            rainMaterial = new Material(shader) { name = "Valley Rain (runtime)" };
            Color streak = new(.78f, .82f, .86f, .34f);
            if (rainMaterial.HasProperty("_BaseColor")) rainMaterial.SetColor("_BaseColor", streak);
            if (rainMaterial.HasProperty("_Color")) rainMaterial.SetColor("_Color", streak);

            var go = new GameObject("Valley Rain");
            go.transform.SetParent(transform, false);
            rain = go.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = rain.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = MaxRainParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = (RainBoxHeight + 3f) / RainFallSpeed;
            main.startSpeed = 0f;
            main.startSize = .02f;
            main.startColor = streak;
            main.gravityModifier = 0f;

            ParticleSystem.VelocityOverLifetimeModule velocity = rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-.6f);
            velocity.y = new ParticleSystem.MinMaxCurve(-RainFallSpeed);
            velocity.z = new ParticleSystem.MinMaxCurve(.3f);

            ParticleSystem.ShapeModule shape = rain.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(RainBoxSize, .1f, RainBoxSize);

            rainEmission = rain.emission;
            rainEmission.rateOverTime = 0f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = rainMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = .045f;
            renderer.lengthScale = 1f;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void UpdateRainParticles()
        {
            if (rain == null) return;
            float intensity = (float)Model.Intensity01;
            if (intensity <= 0f)
            {
                if (rain.isPlaying) rain.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                return;
            }
            rain.transform.position = viewTransform.position + Vector3.up * RainBoxHeight;
            rainEmission.rateOverTime = RainRatePerSecond * intensity;
            if (!rain.isPlaying) rain.Play(true);
        }
    }
}
