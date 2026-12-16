using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // OFF-by-default ValleyTrail pilot motor. Ownership is separate from a claim that the hiker is afloat:
    // the rendered tarn alone supports buoyancy, but collision-driven descent/re-entry can still hold the
    // compact controller outside the rim until real bank contact fits a standing body. Never writes a pose.
    internal sealed class ValleyTarnSurfaceSwim
    {
        internal const float EnterDepth = .95f;
        internal const float ExitDepth = .70f;
        internal const float CapsuleHeight = 1.14f;
        internal const float FloatSoleBelowWater = .55f;
        internal const float Speed = 1.65f; // Stamina never removes the ability to return to shore.
        private const float RiseSpeed = 1.65f;
        private const float SurfaceDownSpeed = 1.25f;
        private const float MouthFallSpeed = 2.60f;
        private const float ShoreProbeLength = .24f;
        private const float ShoreTopAllowance = .42f;
        private const float MaximumSupportReach = .86f;
        private const float LandSweepClearance = .095f;
        private const float BuoyancyGain = 7f;
        private const float VelocityGain = 5.4f;
        private const float MaximumDelta = .05f;

        private readonly CharacterController body;
        private readonly ValleyTarnWading water;
        private readonly TerrainCollider floor;
        private readonly float standHeight, standStep, radius, supportNormal;
        private readonly Vector3 standCenter;
        private readonly int collisionMask;
        private readonly RaycastHit[] groundHits = new RaycastHit[12];
        private readonly RaycastHit[] sweepHits = new RaycastHit[12];
        private readonly Collider[] clearanceHits = new Collider[12];

        private Vector3 horizontalVelocity;
        private float fallVelocity;
        private bool supportedThisMove;
        private bool lastSupported;
        internal bool OwnsMotor { get; private set; }
        internal bool IsAfloat { get; private set; }
        internal float WaterY => IsAfloat ? water.AuthoredWaterY : float.NaN;
        internal float Stroke01 { get; private set; }

        private ValleyTarnSurfaceSwim(ValleyTarnWading source, CharacterController controller)
        {
            water = source;
            floor = source.PhysicalFloor;
            body = controller;
            standHeight = body.height;
            standStep = body.stepOffset;
            standCenter = body.center;
            radius = body.radius;
            supportNormal = Mathf.Cos(body.slopeLimit * Mathf.Deg2Rad);
            int mask = 0;
            for (int layer = 0; layer < 32; layer++)
                if (!Physics.GetIgnoreLayerCollision(body.gameObject.layer, layer)) mask |= 1 << layer;
            collisionMask = mask;
        }

        internal static ValleyTarnSurfaceSwim Create(ValleyTarnWading source, CharacterController controller)
        {
            if (source == null || controller == null || source.PhysicalFloor == null
                || !source.HasExactLakeMaterial
                || Mathf.Abs(controller.height - 2f) > .01f || Mathf.Abs(controller.radius - .5f) > .01f
                || (controller.center - Vector3.up).sqrMagnitude > .0001f
                || (controller.transform.lossyScale - Vector3.one).sqrMagnitude > .000001f
                || controller.skinWidth < .035f || controller.skinWidth > .11f
                || CapsuleHeight <= 2f * controller.radius || controller.slopeLimit < 1f)
                return null;
            return new ValleyTarnSurfaceSwim(source, controller);
        }

        // The released near-sole helper is authoritative for grounded entry; it will not mistake a deck,
        // unsupported airborne position, absent renderer, or old interpolated water AABB for a lake floor.
        internal bool CanEnter(Vector3 currentSole) => body.enabled && body.isGrounded
            && water.TrySampleDepth(currentSole, out float depth) && depth >= EnterDepth && water.HasExactLakeMaterial;

        internal bool TryBegin(Vector3 currentSole)
        {
            if (OwnsMotor || !CanEnter(currentSole)) return false;
            horizontalVelocity = Vector3.zero;
            fallVelocity = 0f;
            lastSupported = false;
            Stroke01 = 0f;
            body.stepOffset = 0f; // set first: stock .30 does not fit the .14m capsule barrel
            body.height = CapsuleHeight;
            body.center = Vector3.up * (CapsuleHeight * .5f); // sole/root fixed; no teleported water entry
            IsAfloat = true;
            OwnsMotor = true;
            return true;
        }

        // Saves keep the existing standing capsule and never serialize water states. A historical version
        // could save on solid terrain below the lake. Do not let that fact become a safe standing location.
        internal bool UnsafeSnapshot(Vector3 standingRoot)
        {
            if (!water.ContainsAuthoredFootprint(standingRoot.x, standingRoot.z)
                || !float.IsFinite(standingRoot.y) || standingRoot.y > water.AuthoredWaterY + .15f)
                return false;

            Vector3 start = new(standingRoot.x, water.AuthoredWaterY + 1f, standingRoot.z);
            // The actual terrain, not a free-standing prop or the lake shader, supplies old depth.
            return floor == null || !floor.enabled || !floor.Raycast(new Ray(start, Vector3.down), out RaycastHit hit, 12f)
                || !ShallowEnough(water.AuthoredWaterY, hit.point.y);
        }

        internal void ObserveContact(ControllerColliderHit hit)
        {
            if (!OwnsMotor || hit.collider != floor || hit.normal.y < supportNormal
                || hit.point.y > body.transform.position.y + .19f || hit.moveDirection.y > .12f) return;
            supportedThisMove = true;
        }

        // Caller has already proved initiation (or a live compact handoff). Only this call moves it, once
        // per simulation tick. Render identity decides whether buoyancy is valid; it doesn't block XZ travel.
        internal Vector3 Step(Vector3 direction, float deltaTime, out bool steppedOntoLand, out float paddledMetres)
        {
            steppedOntoLand = false;
            paddledMetres = 0f;
            Vector3 before = body.transform.position;
            if (!OwnsMotor || !body.enabled || !float.IsFinite(deltaTime) || deltaTime <= 0f)
            {
                Stroke01 = 0f;
                return Vector3.zero;
            }

            float dt = Mathf.Min(deltaTime, MaximumDelta);
            direction.y = 0f;
            if (!float.IsFinite(direction.x) || !float.IsFinite(direction.z)) direction = Vector3.zero;
            Vector3 input = Vector3.ClampMagnitude(direction, 1f);
            bool requested = input.sqrMagnitude > .001f;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, input * Speed, VelocityGain * dt);
            Vector3 horizontalStep = horizontalVelocity * dt;

            bool canFloatHere = TryFloatPlane(before, out float plane);
            bool startedAfloat = IsAfloat && canFloatHere && float.IsFinite(plane);
            // Only the actual current point owns buoyancy. A predicted edge crossing may hit a rock and never
            // happen; never sink the hiker based on a forecast. At the open mouth compact descent and steering
            // begin on the subsequent real off-rim tick, without extending support beyond the water.
            float verticalSpeed;
            if (canFloatHere)
            {
                fallVelocity = 0f;
                verticalSpeed = SurfaceCorrection(plane, before.y);
            }
            else
            {
                fallVelocity = ReleaseGravity(fallVelocity, dt);
                verticalSpeed = fallVelocity;
            }

            // The center and at most .24m ahead must both be physically reachable. Preparing to rise is not
            // grounding; only the native Below/floor-contact after this tick can release ownership.
            bool landingAllowed = !canFloatHere || requested || lastSupported;
            RaycastHit currentFloor = default, aheadFloor = default;
            bool haveCurrent = landingAllowed && TryLandProbe(before, before, out currentFloor);
            Vector3 lookAhead = before + (requested ? input.normalized * ShoreProbeLength : Vector3.zero);
            bool haveAhead = requested && TryLandProbe(before, lookAhead, out aheadFloor);
            if (haveCurrent && (!requested || haveAhead || !canFloatHere))
            {
                float y = currentFloor.point.y - .10f;
                verticalSpeed = Mathf.Clamp((y - before.y) * BuoyancyGain, -RiseSpeed, RiseSpeed);
            }
            else if (haveAhead && aheadFloor.point.y + LandSweepClearance > before.y)
            {
                // A genuine shallow rising floor may otherwise catch the front of the compact capsule before
                // its center gets over support. Rise via collision-tested Move, never a bank warp or snap.
                float startRung = Mathf.Min(aheadFloor.point.y + LandSweepClearance, before.y + ShoreProbeLength);
                verticalSpeed = Mathf.Max(verticalSpeed, Mathf.Clamp((startRung - before.y) * BuoyancyGain, 0f, RiseSpeed));
            }

            supportedThisMove = false;
            CollisionFlags flags = body.Move(horizontalStep + Vector3.up * (verticalSpeed * dt));
            Vector3 after = body.transform.position;
            lastSupported = supportedThisMove && (flags & CollisionFlags.Below) != 0;
            IsAfloat = TryFloatPlane(after, out _);
            if (!IsAfloat && lastSupported) fallVelocity = 0f;
            if (lastSupported && (!IsAfloat || landingAllowed)
                && TryLandProbe(after, after, out RaycastHit finalFloor)
                && after.y - finalFloor.point.y >= -.035f && after.y - finalFloor.point.y <= .20f
                && StandingClearAt(after))
            {
                // Last grounded proof belongs to this shape; the Walker exposes land ground only on its next
                // ordinary Move. Shape is restored in-place after full standing capacity has been probed.
                CancelAndRestoreShape();
                steppedOntoLand = true;
            }

            Vector3 travelled = after - before;
            float distance = new Vector2(travelled.x, travelled.z).magnitude;
            Stroke01 = IsAfloat ? Mathf.Clamp01(distance / (dt * Speed)) : 0f;

            // Only count this Move between two floating samples. Coasting, reversing against
            // momentum, crossing the rim and settling onto the bank earn no stroke distance.
            const float positionTolerance = .00005f; // World-position rounding at the far shore.
            if (startedAfloat && IsAfloat && requested
                && Mathf.Abs(travelled.y) <= RiseSpeed * dt + positionTolerance
                && input.x * travelled.x + input.z * travelled.z > 0f
                && distance <= horizontalStep.magnitude + positionTolerance)
                paddledMetres = distance;
            return travelled;
        }

        private bool TryFloatPlane(Vector3 position, out float plane)
        {
            if (water.TryGetRenderedSurface(position.x, position.z, out plane) && water.HasExactLakeMaterial)
                return true;
            plane = float.NaN;
            return false;
        }

        internal static float SurfaceCorrection(float waterY, float soleY) =>
            Mathf.Clamp((waterY - FloatSoleBelowWater - soleY) * BuoyancyGain, -SurfaceDownSpeed, RiseSpeed);

        internal static float ReleaseGravity(float verticalSpeed, float dt) =>
            Mathf.Max(-MouthFallSpeed, verticalSpeed - 9.81f * dt);

        internal static bool ShallowEnough(float waterY, float supportY) =>
            float.IsFinite(waterY) && float.IsFinite(supportY) && waterY - supportY <= ExitDepth;

        private bool TryLandProbe(Vector3 current, Vector3 candidate, out RaycastHit support)
        {
            support = default;
            Vector3 origin = candidate + Vector3.up * (ShoreTopAllowance + .12f);
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits,
                ShoreTopAllowance + .12f + MaximumSupportReach, collisionMask, QueryTriggerInteraction.Ignore);
            if (count >= groundHits.Length) return false;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = groundHits[i];
                if (IsOwn(hit.collider) || hit.distance >= nearest) continue;
                support = hit;
                nearest = hit.distance;
            }
            if (support.collider != floor || support.normal.y < supportNormal) return false;

            // Only the authored lake can have a shallow swim exit. In its open-mouth continuation reject
            // actual submerged creek support until the player steers back to the lake or onto a genuine bank.
            bool inLake = water.ContainsAuthoredFootprint(candidate.x, candidate.z);
            if (inLake ? !ShallowEnough(water.AuthoredWaterY, support.point.y)
                : ValleyTrailLayout.IsSubmergedCreekSupport(support.point)) return false;

            Vector3 target = support.point + Vector3.up * LandSweepClearance;
            if (target.y > current.y + ShoreTopAllowance || target.y < current.y - MaximumSupportReach
                || !StandingClearAt(target)) return false;

            return CompactSweepClear(current, target);
        }

        private bool CompactSweepClear(Vector3 current, Vector3 target)
        {
            Vector3 direction = target - current;
            float length = direction.magnitude;
            if (length < .005f) return true;
            float castRadius = radius - .045f;
            Vector3 a = current + Vector3.up * radius;
            Vector3 b = current + Vector3.up * (CapsuleHeight - radius);
            int count = Physics.CapsuleCastNonAlloc(a, b, castRadius, direction / length, sweepHits, length,
                collisionMask, QueryTriggerInteraction.Ignore);
            if (count >= sweepHits.Length) return false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = sweepHits[i];
                if (IsOwn(hit.collider)) continue;
                // Allow the proved, upward floor that the CC is about to meet; not a steep wall or prop.
                if (hit.collider == floor && hit.normal.y >= supportNormal
                    && hit.point.y <= Mathf.Max(current.y, target.y) + .045f) continue;
                return false;
            }
            return true;
        }

        private bool StandingClearAt(Vector3 root)
        {
            float checkRadius = radius - .04f;
            Vector3 center = root + standCenter;
            Vector3 segment = Vector3.up * (standHeight * .5f - radius);
            int count = Physics.OverlapCapsuleNonAlloc(center - segment, center + segment, checkRadius, clearanceHits,
                collisionMask, QueryTriggerInteraction.Ignore);
            if (count >= clearanceHits.Length) return false;
            for (int i = 0; i < count; i++)
                if (!IsOwn(clearanceHits[i])) return false;
            return true;
        }

        private bool IsOwn(Collider hit) =>
            hit == null || hit == body || hit.transform == body.transform || hit.transform.IsChildOf(body.transform);

        // Ordinary R/F9 calls while its controller is disabled at their pre-existing safe spawn/standing pose.
        // Real shore exit calls only after body clearance at the current load-bearing support.
        internal void CancelAndRestoreShape()
        {
            if (!OwnsMotor) return;
            body.height = standHeight;
            body.center = standCenter;
            body.stepOffset = standStep;
            IsAfloat = OwnsMotor = lastSupported = supportedThisMove = false;
            horizontalVelocity = Vector3.zero;
            fallVelocity = Stroke01 = 0f;
        }
    }
}
