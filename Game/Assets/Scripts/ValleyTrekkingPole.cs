using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // One optional kit for this Play session. A pole is never a collider or an alternate locomotion source.
    public sealed class ValleyTrekkingPole : MonoBehaviour
    {
        public const float MinimumUphillGrade = .17364818f; // sin(10°), above the existing slow-walk recovery boundary
        public const float MaximumUphillGrade = .53f;
        public const float GripMinimum = .76f;
        public const float GripMaximum = 1.02f;
        public const float MinimumUpDot = .86f;
        public const float MinimumFloorUpDot = .81f;
        public const float UphillStaminaRelief = .15f;
        private const float PoleLength = 1.064f;
        private const float CarryReach = .87f;
        private const float PlantDistance = .24f;
        private const float MaxPlantSeconds = .40f;
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Metallic = Shader.PropertyToID("_Metallic");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");

        private enum Phase { Carry, Lower, Plant, Lift }
        private Phase phase;
        private PrototypeWalker walker;
        private PrototypeOrbitCamera orbit;
        private PrototypeSurvival survival;
        private PrototypeControls controls;
        private PrototypeHikerVisual visual;
        private TerrainCollider floor;
        private Func<float, float, bool> isWater;
        private Mesh mesh;
        private Material material;
        private Texture2D finish;
        private MeshRenderer renderer;
        private Vector3 anchor;
        private float distanceInPhase, ageInPhase;
        private int sampleFrame = -2;

        public bool IsEquipped { get; private set; }
        public bool IsPlantSupported { get; private set; }
        public Vector3 GripPoint { get; private set; }
        public Vector3 TipPoint => renderer != null ? renderer.transform.position : default;
        public Renderer PoleRenderer => renderer;
        public TerrainCollider PlantSurface => IsPlantSupported ? floor : null;
        public bool IsPoleVisible => renderer != null && renderer.enabled;
        internal bool SupportsMovingEffort => IsPlantSupported && Time.frameCount - sampleFrame <= 1 && ReadyForUse;

        internal bool Initialize(PrototypeWalker player, PrototypeOrbitCamera camera, PrototypeSurvival body,
            PrototypeControls input, PrototypeHikerVisual hiker, TerrainCollider substrate, Func<float, float, bool> waterAt,
            Material source)
        {
            if (player == null || camera == null || body == null || input == null || hiker == null || substrate == null
                || !hiker.HasPoleGrip || waterAt == null || source == null || source.shader == null || !source.shader.isSupported
                || !source.HasProperty(BaseMap) || !source.HasProperty(BaseColor)) return false;
            walker = player;
            orbit = camera;
            survival = body;
            controls = input;
            visual = hiker;
            floor = substrate;
            isWater = waterAt;

            var go = new GameObject("Valley Trekking Pole");
            go.transform.SetParent(visual.transform, false); // same visibility rule as the authored third-person hiker
            go.AddComponent<MeshFilter>().sharedMesh = mesh = BuildMesh();
            renderer = go.AddComponent<MeshRenderer>();
            finish = BuildFinish();
            material = new Material(source) { name = "Valley pole · alloy and cork", hideFlags = HideFlags.DontSave };
            material.SetTexture(BaseMap, finish);
            material.SetColor(BaseColor, Color.white);
            if (material.HasProperty(Metallic)) material.SetFloat(Metallic, .08f);
            if (material.HasProperty(Smoothness)) material.SetFloat(Smoothness, .32f);
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.enabled = false;
            return true;
        }

        private bool ReadyOnFoot => isActiveAndEnabled && floor != null && floor.enabled && renderer != null
            && walker != null && walker.IsGrounded && !walker.IsOffTrail && !walker.IsWetRockSkidding
            && orbit != null && !orbit.IsFirstPerson && !orbit.LookLocked && !PrototypeHud.NormalHudSuppressed
            && survival != null && !survival.IsResting && (survival.CurrentPlaceCue != PrototypeSurvival.PlaceCue.Tent)
            && controls != null && controls.PoleInputAvailable && Time.timeScale > 0f;

        private bool ReadyForUse => IsEquipped && ReadyOnFoot && controls.SlowWalkHeld && !controls.RunHeld
            && controls.Movement.y > .5f && walker.CurrentPace == PrototypeWalker.MovementPace.SlowWalk
            && GradeMatches(walker.SignedTravelGrade);
        internal bool OfferOnSlope => ReadyOnFoot && walker.CurrentSlopeDegrees >= 10f
            && walker.CurrentSpeed <= .15f && controls.Movement.sqrMagnitude <= .001f;

        internal bool TryToggle()
        {
            if (!ReadyOnFoot || walker.CurrentSpeed > .15f || !FootSupported()) return false;
            IsEquipped = !IsEquipped;
            ClearUse();
            return true;
        }

        internal static bool GradeMatches(float grade) => grade >= MinimumUphillGrade && grade <= MaximumUphillGrade;

        internal static bool GripFits(float reach, float upDot) =>
            reach >= GripMinimum && reach <= GripMaximum && upDot >= MinimumUpDot && upDot <= 1.0001f;

        internal static float ReducedStaminaEffort(float exertion, float uphillExertion, float surfaceExertion, bool plant)
        {
            // Existing .55 is the slow-walk uphill weighting. Do not reduce the base walking term,
            // spend/restore water, change fatigue, or touch the distinct short-rest/flat-recovery branches.
            return plant ? exertion - uphillExertion * .55f * surfaceExertion * UphillStaminaRelief : exertion;
        }

        // Called after actual CharacterController.Move and before posing the rig that the pole will follow.
        internal bool PrepareUse(float moved, float dt)
        {
            bool live = ReadyForUse && walker.CurrentSpeed > .15f && moved > .0001f && dt > 0f
                && float.IsFinite(moved) && float.IsFinite(dt) && FootSupported();
            if (!live) ClearUse();
            return live;
        }

        // One measured movement sample and one optional held tip. The same LastMove pace/sample supplies
        // Survival.Update regardless of its relative order, with live input/view guards for modal changes.
        internal void FollowGrip(Vector3 movement, float dt)
        {
            IsPlantSupported = false;
            if (!visual.TryGetPoleGrip(out Vector3 hand) || !ReadyForUse)
            {
                ClearUse();
                return;
            }
            GripPoint = hand;
            Vector3 direction = new Vector3(movement.x, 0f, movement.z).normalized;
            if (direction.sqrMagnitude < .99f || Vector3.Dot(visual.transform.forward, direction) < .82f)
            {
                ClearUse();
                return;
            }

            Vector3 carryAxis = (Vector3.up * .79f + direction * .60f - visual.transform.right * .14f).normalized;
            distanceInPhase += new Vector2(movement.x, movement.z).magnitude;
            ageInPhase += dt;
            if (phase == Phase.Carry && distanceInPhase >= .14f && visual.PoleGripReady)
            {
                Vector3 aim = hand + direction * .17f + visual.transform.right * .035f;
                if (TryFindDryFloor(aim + Vector3.up * .18f, 1.45f, out RaycastHit floorHit) && FitsAnchor(hand, floorHit.point))
                {
                    anchor = floorHit.point;
                    ChangePhase(Phase.Lower);
                }
                else ChangePhase(Phase.Carry); // no every-frame probing at one obstructed point
            }

            if (phase != Phase.Carry && !FitsAnchor(hand, anchor))
                ChangePhase(Phase.Carry);
            if (phase == Phase.Lower && (distanceInPhase >= .11f || ageInPhase >= .22f))
                ChangePhase(Phase.Plant);
            if (phase == Phase.Plant && (distanceInPhase >= PlantDistance || ageInPhase >= MaxPlantSeconds))
                ChangePhase(Phase.Lift);
            if (phase == Phase.Lift && (distanceInPhase >= .14f || ageInPhase >= .24f))
                ChangePhase(Phase.Carry);

            Vector3 tip = hand - carryAxis * CarryReach;
            if (phase != Phase.Carry)
            {
                Vector3 reach = hand - anchor;
                float weight = phase == Phase.Lower ? Mathf.SmoothStep(0f, 1f, Mathf.Max(distanceInPhase / .11f, ageInPhase / .22f))
                    : phase == Phase.Lift ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.Max(distanceInPhase / .14f, ageInPhase / .24f))
                    : 1f;
                if (phase == Phase.Plant)
                {
                    tip = anchor; // world-fixed: never project anew while bearing weight, or drag through terrain
                    IsPlantSupported = true;
                    sampleFrame = Time.frameCount;
                }
                else
                    tip = hand - Vector3.Slerp(carryAxis, reach.normalized, weight) * Mathf.Lerp(CarryReach, reach.magnitude, weight);
            }
            // Rigid shaft from real foam/cork grip to its tip. No telescoping/stretch scale to force a contact.
            renderer.transform.SetPositionAndRotation(tip, Quaternion.FromToRotation(Vector3.up, (hand - tip).normalized));
            renderer.enabled = true;
        }

        private static bool FitsAnchor(Vector3 hand, Vector3 tip)
        {
            Vector3 towardGrip = hand - tip;
            float reach = towardGrip.magnitude;
            return reach > 0f && GripFits(reach, towardGrip.y / reach);
        }

        private bool FootSupported() => TryFindDryFloor(walker.transform.position + Vector3.up * .32f, .60f, out _);

        private bool TryFindDryFloor(Vector3 origin, float rayLength, out RaycastHit hit) =>
            Physics.Raycast(origin, Vector3.down, out hit, rayLength, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            && hit.collider == floor && hit.normal.y >= MinimumFloorUpDot && !isWater(hit.point.x, hit.point.z);

        private void ChangePhase(Phase next)
        {
            phase = next;
            distanceInPhase = ageInPhase = 0f;
        }

        internal void ClearUse()
        {
            if (renderer != null) renderer.enabled = false;
            IsPlantSupported = false;
            sampleFrame = -2;
            ChangePhase(Phase.Carry);
        }

        private void OnDisable()
        {
            ClearUse();
            if (visual != null) visual.SetPoleGripPose(false, 0f);
        }

        private void OnDestroy()
        {
            if (renderer != null) Destroy(renderer.gameObject);
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            if (finish != null) Destroy(finish);
        }

        private static Mesh BuildMesh()
        {
            // One small authored lathe; ferrule, adjustable alloy shaft, collar and long cork grip.
            const int sides = 10;
            Vector2[] rings =
            {
                new(0f, .002f), new(.024f, .005f), new(.066f, .006f), new(.086f, .018f),
                new(.100f, .018f), new(.113f, .0067f), new(.39f, .008f), new(.42f, .0105f),
                new(.453f, .0105f), new(.48f, .0088f), new(.738f, .010f), new(.754f, .018f),
                new(1.028f, .019f), new(1.055f, .021f), new(PoleLength, .008f)
            };
            int ringWidth = sides + 1;
            var points = new Vector3[rings.Length * ringWidth];
            var uv = new Vector2[points.Length];
            var faces = new int[(rings.Length - 1) * sides * 6 + (sides - 2) * 6];
            int count = 0;
            for (int row = 0; row < rings.Length; row++)
            for (int col = 0; col <= sides; col++)
            {
                float angle = Mathf.PI * 2f * col / sides;
                int i = row * ringWidth + col;
                points[i] = new Vector3(Mathf.Cos(angle) * rings[row].y, rings[row].x, Mathf.Sin(angle) * rings[row].y);
                uv[i] = new Vector2(.5f, rings[row].x / PoleLength);
                if (row == rings.Length - 1 || col == sides) continue;
                faces[count++] = i; faces[count++] = i + ringWidth; faces[count++] = i + 1;
                faces[count++] = i + 1; faces[count++] = i + ringWidth; faces[count++] = i + ringWidth + 1;
            }
            int end = (rings.Length - 1) * ringWidth;
            for (int i = 1; i < sides - 1; i++)
            {
                faces[count++] = 0; faces[count++] = i; faces[count++] = i + 1;
                faces[count++] = end; faces[count++] = end + i + 1; faces[count++] = end + i;
            }

            var mesh = new Mesh { name = "VT pole · 1.064 m", hideFlags = HideFlags.DontSave };
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.triangles = faces;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Texture2D BuildFinish()
        {
            const int resolution = 128;
            var texture = new Texture2D(1, resolution, TextureFormat.RGBA32, false)
            {
                name = "VT pole finish", wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            var colors = new Color32[resolution];
            for (int i = 0; i < resolution; i++)
            {
                float y = (i + .5f) * PoleLength / resolution;
                if (y < .07f) colors[i] = new Color32(123, 126, 119, 255);
                else if (y < .12f || y > 1.03f || (y > .42f && y < .47f))
                    colors[i] = new Color32(36, 40, 37, 255);
                else if (y >= .754f)
                    colors[i] = new Color32((byte)(166 + i % 7), (byte)(124 + i % 9), (byte)(79 + i % 5), 255);
                else if (y >= .70f) colors[i] = new Color32(191, 158, 83, 255);
                else colors[i] = new Color32(61, 85, 77, 255);
            }
            texture.SetPixels32(colors);
            texture.Apply(false, true);
            return texture;
        }
    }
}
