using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace TrekkingOnline.Prototype
{
    // GDD §04: a fixed morning visibility change at the summit, separate from the hike's one shower.
    // No owned time/weather state; the restored clock and hiker position describe the very next render.
    public sealed class ValleySummitFog : MonoBehaviour
    {
        public const double Onset = 7 * 3600 + 12 * 60;
        public const double FullFrom = 7 * 3600 + 24 * 60;
        public const double FullThrough = 8 * 3600 + 3 * 60;
        public const double ClearBy = 8 * 3600 + 17 * 60;
        public const float FullRadius = 42f;
        public const float OuterRadius = 99f;
        public const float LowerAltitudeOffset = -15f;
        public const float FullAltitudeOffset = -5f;
        public const float PeakFogStart = 15f;
        public const float PeakFogEnd = 375f;

        private PrototypeWorldClock worldClock;
        private Transform hiker;
        private Camera view;
        private Vector3 summit;
        private Scene owner;
        private bool bound, subscribed, sceneSubscribed, yielded;
        private bool wroteStart, wroteEnd;
        private float fromStart, fromEnd, expectedStart, expectedEnd;
        private int leaseFrame;

        public float LastWeight { get; private set; }
        public float LastFogStart { get; private set; }
        public float LastFogEnd { get; private set; }
        public int AppliedRenderCount { get; private set; }
        public int RestoreCount { get; private set; }
        public bool HasRenderLease => wroteStart || wroteEnd;
        public bool YieldedToAnotherOwner => yielded;

        internal void Initialize(PrototypeWorldClock clock, Transform walker, Camera originalView, Vector3 actualSummit)
        {
            if (bound || clock == null || walker == null || originalView == null) return;
            worldClock = clock;
            hiker = walker;
            view = originalView;
            summit = actualSummit;
            owner = gameObject.scene;
            bound = true;
            Subscribe();
        }

        internal static float WeightAt(double secondsOfDay, Vector3 relative)
        {
            if (!(secondsOfDay > Onset && secondsOfDay < ClearBy)
                || !float.IsFinite(relative.x) || !float.IsFinite(relative.y) || !float.IsFinite(relative.z)
                || relative.y <= LowerAltitudeOffset) return 0f;
            double radiusSq = (double)relative.x * relative.x + (double)relative.z * relative.z;
            if (!(radiusSq < OuterRadius * OuterRadius)) return 0f;

            double hourWeight = Smooth01((secondsOfDay - Onset) / (FullFrom - Onset))
                * Smooth01((ClearBy - secondsOfDay) / (ClearBy - FullThrough));
            double heightWeight = Smooth01((relative.y - LowerAltitudeOffset) / (FullAltitudeOffset - LowerAltitudeOffset));
            double radiusWeight = radiusSq <= FullRadius * FullRadius ? 1d
                : Smooth01((OuterRadius - Math.Sqrt(radiusSq)) / (OuterRadius - FullRadius));
            return (float)(hourWeight * heightWeight * radiusWeight);
        }

        private static double Smooth01(double t)
        {
            t = Math.Min(1d, Math.Max(0d, t));
            return t * t * (3d - 2d * t);
        }

        internal static bool TryRanges(float start, float end, float weight, out float nextStart, out float nextEnd)
        {
            nextStart = start;
            nextEnd = end;
            if (!float.IsFinite(start) || !float.IsFinite(end) || !(start >= 0f && end > start)
                || !(weight > 0f && weight <= 1f)) return false;
            // Do not brighten a scene already configured with denser fog, or take over its flag/mode/color.
            nextStart = Mathf.Lerp(start, Mathf.Min(start, PeakFogStart), weight);
            nextEnd = Mathf.Lerp(end, Mathf.Min(end, PeakFogEnd), weight);
            return nextStart != start || nextEnd != end;
        }

        private void OnEnable() => Subscribe();

        private void Subscribe()
        {
            if (!bound || subscribed || !isActiveAndEnabled) return;
            subscribed = true;
            RenderPipelineManager.beginCameraRendering += BeginCamera;
            RenderPipelineManager.endCameraRendering += EndCamera;
            RenderPipelineManager.endContextRendering += EndContext;
            if (!sceneSubscribed)
            {
                SceneManager.activeSceneChanged += ActiveSceneChanged;
                SceneManager.sceneUnloaded += SceneUnloaded;
                sceneSubscribed = true;
            }
        }

        private void OnDisable()
        {
            if (subscribed)
            {
                RenderPipelineManager.beginCameraRendering -= BeginCamera;
                RenderPipelineManager.endCameraRendering -= EndCamera;
                RenderPipelineManager.endContextRendering -= EndContext;
                subscribed = false;
            }
            FinishDisable();
        }

        private void OnDestroy() => FinishDisable();

        private void FinishDisable()
        {
            Restore();
            if (!HasRenderLease || !owner.isLoaded) StopListeningToScenes();
        }

        private void StopListeningToScenes()
        {
            if (!sceneSubscribed) return;
            SceneManager.activeSceneChanged -= ActiveSceneChanged;
            SceneManager.sceneUnloaded -= SceneUnloaded;
            sceneSubscribed = false;
        }

        private void LateUpdate()
        {
            // Least-common fallback: no callback after an aborted render. A normally completed camera returns
            // the scene to baseline within its own render, including the existing offscreen photo request.
            if (HasRenderLease && leaseFrame != Time.frameCount) Restore();
        }

        private bool OwnSceneIsActive => owner.IsValid() && SceneManager.GetActiveScene() == owner;

        private void BeginCamera(ScriptableRenderContext _, Camera camera)
        {
            if (HasRenderLease) Restore(); // a different camera must not inherit even an abandoned lease
            if (!isActiveAndEnabled || yielded || HasRenderLease || camera != view || camera == null || !camera.isActiveAndEnabled
                || camera.cameraType != CameraType.Game || !OwnSceneIsActive || camera.gameObject.scene != owner
                || hiker == null || hiker.gameObject.scene != owner || worldClock == null || !worldClock.isActiveAndEnabled) return;

            LastWeight = 0f;
            LastFogStart = RenderSettings.fogStartDistance;
            LastFogEnd = RenderSettings.fogEndDistance;
            if (!RenderSettings.fog || RenderSettings.fogMode != FogMode.Linear) return;

            float weight = WeightAt(worldClock.Clock.SecondsOfDay, hiker.position - summit);
            if (!TryRanges(LastFogStart, LastFogEnd, weight, out float nextStart, out float nextEnd)) return;
            fromStart = LastFogStart;
            fromEnd = LastFogEnd;
            leaseFrame = Time.frameCount;
            try
            {
                if (nextStart != fromStart)
                {
                    expectedStart = nextStart;
                    wroteStart = true;
                    RenderSettings.fogStartDistance = nextStart;
                    expectedStart = RenderSettings.fogStartDistance;
                }
                if (nextEnd != fromEnd)
                {
                    expectedEnd = nextEnd;
                    wroteEnd = true;
                    RenderSettings.fogEndDistance = nextEnd;
                    expectedEnd = RenderSettings.fogEndDistance;
                }
                LastWeight = weight;
                LastFogStart = RenderSettings.fogStartDistance;
                LastFogEnd = RenderSettings.fogEndDistance;
                AppliedRenderCount++;
            }
            catch (UnityException)
            {
                Restore();
                yielded = true;
            }
        }

        private void EndCamera(ScriptableRenderContext _, Camera camera)
        {
            if (camera == view) Restore();
        }

        private void EndContext(ScriptableRenderContext _, List<Camera> cameras) => Restore();

        private void ActiveSceneChanged(Scene previous, Scene current)
        {
            // RenderSettings addresses the new active scene now. Never write old values into it. If the old
            // scene stays loaded additively, any unfinished lease can be returned when it is active again.
            if (current != owner) return;
            Restore();
            if (!subscribed && !HasRenderLease) StopListeningToScenes();
        }

        private void SceneUnloaded(Scene scene)
        {
            if (scene != owner) return;
            wroteStart = wroteEnd = false; // the departed scene's private render settings no longer exist
            StopListeningToScenes();
        }

        private void Restore()
        {
            if (!HasRenderLease || !OwnSceneIsActive) return;
            bool restoreStart = wroteStart && RenderSettings.fogStartDistance == expectedStart;
            bool restoreEnd = wroteEnd && RenderSettings.fogEndDistance == expectedEnd;
            if ((wroteStart && !restoreStart) || (wroteEnd && !restoreEnd)) yielded = true;
            wroteStart = wroteEnd = false;
            if (restoreStart) RenderSettings.fogStartDistance = fromStart;
            if (restoreEnd) RenderSettings.fogEndDistance = fromEnd;
            if (restoreStart || restoreEnd) RestoreCount++;
        }
    }
}
