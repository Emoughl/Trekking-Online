using System;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // A render-only cue on the real Cirque Tarn. The existing locomotion sampler, not the visual,
    // decides whether the hiker is in water. Two fixed, expiring strokes; no objects are spawned.
    internal sealed class ValleyTarnWake : MonoBehaviour
    {
        private static readonly Vector2 Shore = new(-8.694318f, 120.275164f);
        private const float Radius = 4.6f;
        private const float MaximumDepth = .37f;
        private const float MinimumSpeed = .18f;
        private const float MaximumFrameMotion = .45f;
        internal const float FirstSpacing = .15f;
        internal const float WakeSpacing = .46f;
        // One wash per arm at cruising speed (1.65 m/s, about 1.08 cycles/s).
        private const float SwimSpacing = .76f;
        private const float PaddleOffset = .26f;
        internal const double Lifetime = .44d;
        private static readonly int Lake = Shader.PropertyToID("_Lake");
        private static readonly int WakeA = Shader.PropertyToID("_TarnWakeA");
        private static readonly int WakeB = Shader.PropertyToID("_TarnWakeB");
        private static readonly int HeadingA = Shader.PropertyToID("_TarnWakeHeadingA");
        private static readonly int HeadingB = Shader.PropertyToID("_TarnWakeHeadingB");

        private MeshRenderer view;
        private MeshFilter filter;
        private Mesh surface;
        private Material material;
        private Shader lakeShader;
        private MaterialPropertyBlock block;
        private Matrix4x4 waterToWorld;
        private ValleyTarnWading wetShore;
        private PrototypeWalker walker;
        private PrototypeControls controls;
        private CharacterController controller;
        private PrototypeSurvival survival;
        private bool subscribed, primed, publishing;
        private bool swimPrimed, rightSide;
        private double lastTime;
        private Vector3 lastPosition;
        private float untilWake = FirstSpacing;
        private Pulse first, second;
        internal int ActiveWakeCount { get; private set; }
        internal int EmittedWakeCount { get; private set; }

        internal static void Attach(Transform tarn, ValleyTarnWading wading,
                                    PrototypeWalker hiker, PrototypeControls input, PrototypeSurvival condition)
        {
            if (tarn == null || wading == null || hiker == null || input == null || condition == null
                || tarn.name != "Cirque Tarn" || !tarn.TryGetComponent(out MeshRenderer view)
                || !tarn.TryGetComponent(out MeshFilter filter) || !hiker.TryGetComponent(out CharacterController body)
                || hiker.gameObject.scene != tarn.gameObject.scene || tarn.GetComponent<ValleyTarnWake>() != null)
                return;

            Material material = view.sharedMaterial;
            if (material == null || view.sharedMaterials.Length != 1 || material.shader == null
                || material.shader.name != "Trekking/Creek" || !material.HasProperty(Lake) || material.GetFloat(Lake) < .99f
                || !material.HasProperty(WakeA) || !material.HasProperty(WakeB)
                || !material.HasProperty(HeadingA) || !material.HasProperty(HeadingB))
                return;

            var block = new MaterialPropertyBlock();
            view.GetPropertyBlock(block);
            // Don't take over a renderer whose private wake properties already have another owner.
            if (block.HasVector(WakeA) || block.HasVector(WakeB)
                || block.HasVector(HeadingA) || block.HasVector(HeadingB)) return;

            var wake = tarn.gameObject.AddComponent<ValleyTarnWake>();
            wake.view = view;
            wake.filter = filter;
            wake.surface = filter.sharedMesh;
            wake.material = material;
            wake.lakeShader = material.shader;
            wake.block = block;
            wake.waterToWorld = tarn.localToWorldMatrix;
            wake.wetShore = wading;
            wake.walker = hiker;
            wake.controls = input;
            wake.controller = body;
            wake.survival = condition;
            if (wake.isActiveAndEnabled) wake.Subscribe();
        }

        private void Subscribe()
        {
            if (!subscribed && survival != null)
            {
                survival.ExpeditionRepositioned += Clear;
                subscribed = true;
            }
        }

        private void Unsubscribe()
        {
            if (subscribed && survival != null) survival.ExpeditionRepositioned -= Clear;
            subscribed = false;
        }

        private void OnEnable() => Subscribe();
        private void OnDisable()
        {
            Unsubscribe();
            Clear();
        }
        private void OnApplicationQuit() => Clear();

        private bool SurfaceIsCurrent() =>
            view != null && view.enabled && !view.forceRenderingOff
            && filter != null && surface != null && filter.sharedMesh == surface
            && transform.localToWorldMatrix.Equals(waterToWorld)
            && material != null && view.sharedMaterial == material;

        private void LateUpdate()
        {
            if (walker == null || controls == null || controller == null || survival == null)
            {
                Clear();
                return;
            }

            bool afloat = walker.IsSurfaceSwimming;
            if (swimPrimed && !afloat) Clear(); // Compact creek descent and landing cannot carry a swim wake.

            Vector3 position = walker.transform.position;
            Vector3 from = lastPosition;
            double time = Time.timeAsDouble, fromTime = lastTime;
            bool ready = primed;
            primed = true;
            lastTime = time;
            lastPosition = position;

            float frameTime = Time.deltaTime;
            if (afloat)
            {
                Swim(from, position, fromTime, time, frameTime);
                return;
            }

            Vector2 offset = new(position.x - Shore.x, position.z - Shore.y);
            bool near = offset.sqrMagnitude <= Radius * Radius;
            if ((near || publishing) && !SurfaceIsCurrent())
            {
                Clear();
                return;
            }
            if (!near)
            {
                // Leaving the small site stops adding pulses; a last visible pulse can finish on the real water.
                untilWake = FirstSpacing;
                if (publishing) Paint(time);
                return;
            }

            Vector3 move = position - from;
            Vector2 horizontal = new(move.x, move.z);
            float distance = horizontal.magnitude;
            float priorDepth = walker.CurrentTarnDepthMeters;
            double elapsed = time - fromTime;
            // Compare against the distance measured immediately around that exact CharacterController.Move.
            // A UI/reset/restore/teleport is not a swim stroke, even with a held raw keyboard key.
            if (!ready || !ValidMotion(distance, frameTime, elapsed, walker.CurrentSpeed)
                || controls.Movement.sqrMagnitude <= .001f || !walker.IsGrounded || !controller.isGrounded
                || survival.IsResting || !AcceptDepth(priorDepth))
            {
                untilWake = FirstSpacing;
                Paint(time);
                return;
            }

            // ValidMotion keeps each distance below one interval even if a frame hitches.
            if (AdvanceDistance(ref untilWake, distance, out float crossedAt))
            {
                float footOffset = controller.center.y - controller.height * .5f;
                Vector3 sole = position + Vector3.up * footOffset;
                // The public motion sample was taken before moving; recheck only on earned pulses at both
                // actual post-Move position and the interpolated birth, so the last step onto shore adds nothing.
                Vector3 birth = Vector3.LerpUnclamped(from, position, crossedAt) + Vector3.up * footOffset;
                if (wetShore.TrySampleDepth(sole, out float endDepth) && AcceptDepth(endDepth)
                    && wetShore.TrySampleDepth(birth, out float depth) && AcceptDepth(depth))
                {
                    Vector2 direction = horizontal / distance;
                    Vector2 center = new(birth.x, birth.z);
                    double born = BirthTime(fromTime, time, crossedAt);
                    float strength = Mathf.Lerp(.53f, 1f, Mathf.InverseLerp(.03f, .20f, depth));
                    var pulse = new Pulse(center, direction, born, strength);
                    if (Admit(ref first, ref second, pulse)) EmittedWakeCount++;
                }
                else untilWake = FirstSpacing;
            }
            Paint(time);
        }

        private bool OnSwimPlane(Vector3 position)
        {
            // The compact motor also handles the creek mouth. Verify the original material and
            // rendered rim without fetching the shader name or allocating a material array.
            float plane = walker.SurfaceSwimWaterY;
            if (!float.IsFinite(plane) || !SurfaceIsCurrent() || lakeShader == null
                || material.shader != lakeShader || !lakeShader.isSupported) return false;
            float lake = material.GetFloat(Lake);
            return lake >= .99f && lake <= 1f
                && wetShore.TryGetRenderedSurface(position.x, position.z, out float rendered) && plane == rendered;
        }

        private void Swim(Vector3 from, Vector3 position, double fromTime, double time, float dt)
        {
            if (!walker.IsSurfaceSwimMotorFrame || !walker.isActiveAndEnabled || !controller.enabled
                || survival.IsResting || !double.IsFinite(time) || !float.IsFinite(position.y) || !OnSwimPlane(position))
            {
                Clear();
                return;
            }

            if (!swimPrimed)
            {
                swimPrimed = true; // Both ends of a stroke must be consecutive samples on the lake.
                untilWake = FirstSpacing;
                Paint(time);
                return;
            }

            Vector2 horizontal = new(position.x - from.x, position.z - from.z);
            float distance = horizontal.magnitude;
            float stroke = walker.SurfaceSwimStroke01;
            float speed = walker.CurrentSpeed;
            double elapsed = time - fromTime;
            // CurrentSpeed uses the whole frame. Stroke01 uses Step's capped integration time.
            // Check both against actual world travel, even if a teleport would saturate Stroke01.
            float limit = ValleyTarnSurfaceSwim.Speed * Mathf.Min(dt, .05f);
            const float epsilon = .00005f; // position rounding at the far shore
            if (!(dt > 0f && dt <= .12f && elapsed > 0d && elapsed <= .121d)
                || !(stroke >= 0f && stroke <= 1f) || !float.IsFinite(speed) || !float.IsFinite(distance)
                || Mathf.Abs(position.y - from.y) > .12f
                || Mathf.Abs(distance - speed * dt) > epsilon || Mathf.Abs(distance - stroke * limit) > epsilon)
            {
                Clear();
                return;
            }

            float input = controls.Movement.sqrMagnitude;
            if (!(input > .001f) || !float.IsFinite(input) || stroke <= 0f || speed < MinimumSpeed || distance <= 0f)
                untilWake = FirstSpacing; // Let the existing wash fade when treading water.
            else if (AdvancePulse(ref untilWake, distance, SwimSpacing, out float crossedAt))
            {
                Vector2 direction = horizontal / distance;
                Vector2 side = new(-direction.y, direction.x);
                Vector2 center = new Vector2(from.x, from.z) + horizontal * crossedAt
                    + side * (rightSide ? -PaddleOffset : PaddleOffset);
                if (wetShore.ContainsAuthoredFootprint(center.x, center.y))
                {
                    var pulse = new Pulse(center, direction, BirthTime(fromTime, time, crossedAt),
                        Mathf.Lerp(.65f, 1f, stroke));
                    if (Admit(ref first, ref second, pulse))
                    {
                        rightSide = !rightSide;
                        EmittedWakeCount++;
                    }
                }
            }
            Paint(time);
        }

        internal static bool AcceptDepth(float depth) =>
            depth > ValleyTarnWading.NeutralDepth && depth <= MaximumDepth;

        internal static bool ValidMotion(float distance, float frameTime, double elapsed, float speed) =>
            float.IsFinite(distance) && float.IsFinite(speed) && speed >= MinimumSpeed
            && frameTime > 0f && frameTime <= .12f && elapsed > 0d && elapsed <= .121d
            && distance > 0f && distance <= MaximumFrameMotion
            && Mathf.Abs(distance - speed * frameTime) <= .006f + .035f * distance;

        internal static bool AdvanceDistance(ref float until, float distance, out float timeFraction) =>
            AdvancePulse(ref until, distance, WakeSpacing, out timeFraction);

        private static bool AdvancePulse(ref float until, float distance, float spacing, out float timeFraction)
        {
            timeFraction = 0f;
            if (distance < until)
            {
                until -= distance;
                return false;
            }
            timeFraction = until / distance;
            until = spacing - (distance - until);
            return true;
        }

        internal static double BirthTime(double from, double to, float fraction) => from + (to - from) * fraction;

        internal static bool Admit(ref Pulse first, ref Pulse second, Pulse pulse)
        {
            if (!first.Live(pulse.Born)) { first = pulse; return true; }
            if (!second.Live(pulse.Born)) { second = pulse; return true; }
            return false; // never erase a still-fading wake to admit another
        }

        private void Paint(double time)
        {
            bool a = first.Live(time), b = second.Live(time);
            ActiveWakeCount = (a ? 1 : 0) + (b ? 1 : 0);
            if (ActiveWakeCount == 0 && !publishing) return;
            if (view == null || block == null) { publishing = false; return; }
            // Renderer-wide MPB, owned by this single surface. Reread to retain any unrelated overrides.
            view.GetPropertyBlock(block);
            block.SetVector(WakeA, a ? first.Data(time) : Vector4.zero);
            block.SetVector(WakeB, b ? second.Data(time) : Vector4.zero);
            block.SetVector(HeadingA, a ? first.Heading : Vector4.zero);
            block.SetVector(HeadingB, b ? second.Heading : Vector4.zero);
            view.SetPropertyBlock(block);
            publishing = ActiveWakeCount > 0;
        }

        private void Clear()
        {
            primed = swimPrimed = rightSide = false;
            untilWake = FirstSpacing;
            first = default;
            second = default;
            // Unity MPB has no remove-one-key: zero only our four fields; never clear/replace unrelated fields.
            Paint(0d);
        }

        internal readonly struct Pulse
        {
            private readonly Vector2 center, direction;
            private readonly float strength;
            internal readonly double Born;

            internal Pulse(Vector2 center, Vector2 direction, double born, float strength)
                => (this.center, this.direction, Born, this.strength) = (center, direction, born, strength);

            internal bool Live(double time) => strength > 0f && time >= Born && time - Born < Lifetime;

            internal Vector4 Data(double time)
                => new(center.x, center.y, (float)((time - Born) / Lifetime), strength);

            internal Vector4 Heading => new(direction.x, direction.y, 0f, 0f);
        }
    }
}
