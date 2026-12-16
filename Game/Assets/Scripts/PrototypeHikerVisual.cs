using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeHikerVisual : MonoBehaviour
    {
        private const float StrideLength = 1.6f;
        private const float MaxWalkableNormalY = 0.7071f;
        private const float FootRayUp = 0.48f;
        private const float FootRayDown = 0.65f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Jacket = new(0.94f, 0.39f, 0.13f);
        private static readonly Color Trousers = new(0.13f, 0.24f, 0.29f);
        private static readonly Color Boots = new(0.16f, 0.12f, 0.11f);
        private static readonly Color Skin = new(0.76f, 0.52f, 0.35f);
        private static readonly Color Pack = new(0.17f, 0.46f, 0.43f);

        private const float SwimMouthAboveWater = .143f;
        private const int SwimLeftArm = 5, SwimRightArm = 7, SwimLeftLeg = 9, SwimRightLeg = 12;
        private PrototypeWalker swimWalker;
        private bool swimOwnerRead, triedSwimStockRig;
        private SkinnedMeshRenderer swimStockRenderer;
        private Mesh swimStockMesh;
        private Transform[] swimBones;
        private Quaternion[] swimBind, swimEntryRotation;
        private Vector3 swimEntryHips;
        private float swimBlend, swimDrive, swimPhase;

        internal bool SurfaceSwimPoseActive { get; private set; }

        private Transform upperBody;
        private Transform leftArm;
        private Transform rightArm;
        private Transform leftLeg;
        private Transform rightLeg;

        private bool usesCustomModel;
        private bool hasRigBones;
        private Terrain ground;
        private Transform pack;
        private Transform leftFoot;
        private Transform rightFoot;
        private Quaternion leftAnkleRest;
        private Quaternion rightAnkleRest;
        private float ankleHeight;
        private float grade;
        private float paceBlend;
        private float stride = StrideLength;
        private Transform rigHips;
        private Transform rigSpine;
        private Transform rigChest;
        private Transform rigLeftUpperArm;
        private Transform rigLeftLowerArm;
        private Transform rigRightUpperArm;
        private Transform rigRightLowerArm;
        private Transform poleHand;
        private Transform poleFingers;
        private float poleGripBlend;
        private Transform rigLeftUpperLeg;
        private Transform rigLeftLowerLeg;
        private Transform rigRightUpperLeg;
        private Transform rigRightLowerLeg;

        private Vector3 restHipsPos;
        private Quaternion restHipsRot;
        private Quaternion restSpineRot;
        private Quaternion restChestRot;
        private Quaternion restLeftUpperArmRot;
        private Quaternion restLeftLowerArmRot;
        private Quaternion restRightUpperArmRot;
        private Quaternion restRightLowerArmRot;
        private Quaternion restLeftUpperLegRot;
        private Quaternion restLeftLowerLegRot;
        private Quaternion restRightUpperLegRot;
        private Quaternion restRightLowerLegRot;

        private Material material;
        private readonly RaycastHit[] footHits = new RaycastHit[12];
        private float stridePhase;
        internal bool FootfallDue { get; private set; }
        private float idleTime;
        private float walkBlend;
        private float exertionLevel;
        private float restBlend;
        private bool crouchRigFits;
        private bool wantsCrouch;
        private float crouchBlend;
        private bool isResting;
        private bool wantsTentSit;
        private float tentSitBlend;
        private Quaternion tentEntryHeading = Quaternion.identity;
        private Quaternion tentHeading = Quaternion.identity;

        public void Initialize(Material sharedMaterial, GameObject customModelPrefab = null)
        {
            material = sharedMaterial;
            if (customModelPrefab != null)
            {
                GameObject model = Instantiate(customModelPrefab, transform);
                model.name = "Custom Hiker Model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                foreach (Collider col in model.GetComponentsInChildren<Collider>(true))
                {
                    col.enabled = false;
                    Destroy(col);
                }
                usesCustomModel = true;
                BindRigBones(model.transform);
                return;
            }

            upperBody = CreateJoint("Upper Body", transform, Vector3.up * 0.88f);
            CreatePart("Jacket", upperBody, new Vector3(0f, 0.27f, 0f), new Vector3(0.55f, 0.55f, 0.32f), Jacket);
            CreatePart("Head", upperBody, new Vector3(0f, 0.72f, 0.03f), new Vector3(0.30f, 0.31f, 0.28f), Skin);
            CreatePart("Hat", upperBody, new Vector3(0f, 0.88f, 0.03f), new Vector3(0.34f, 0.12f, 0.32f), Pack);
            CreatePart("Visor", upperBody, new Vector3(0f, 0.84f, 0.21f), new Vector3(0.31f, 0.04f, 0.15f), Pack);
            CreatePart("Backpack", upperBody, new Vector3(0f, 0.32f, -0.23f), new Vector3(0.42f, 0.51f, 0.26f), Pack);
            CreatePart("Bedroll", upperBody, new Vector3(0f, 0.58f, -0.23f), new Vector3(0.46f, 0.13f, 0.19f), Boots);

            leftArm = CreateArm("Left Arm", -0.34f);
            rightArm = CreateArm("Right Arm", 0.34f);
            leftLeg = CreateLeg("Left Leg", -0.15f);
            rightLeg = CreateLeg("Right Leg", 0.15f);
        }

        private void BindRigBones(Transform root)
        {
            leftFoot = FindBone(root, "LeftFoot");
            rightFoot = FindBone(root, "RightFoot");
            if (leftFoot != null) leftAnkleRest = leftFoot.localRotation;
            if (rightFoot != null) rightAnkleRest = rightFoot.localRotation;
            rigHips = FindBone(root, "Hips");
            rigSpine = FindBone(root, "Spine");
            rigChest = FindBone(root, "Chest");
            rigLeftUpperArm = FindBone(root, "LeftUpperArm");
            rigLeftLowerArm = FindBone(root, "LeftLowerArm");
            rigRightUpperArm = FindBone(root, "RightUpperArm");
            rigRightLowerArm = FindBone(root, "RightLowerArm");
            poleHand = FindBone(root, "RightHand");
            poleFingers = FindBone(root, "RightFingers");
            rigLeftUpperLeg = FindBone(root, "LeftUpperLeg");
            rigLeftLowerLeg = FindBone(root, "LeftLowerLeg");
            rigRightUpperLeg = FindBone(root, "RightUpperLeg");
            rigRightLowerLeg = FindBone(root, "RightLowerLeg");

            hasRigBones = rigHips != null && rigLeftUpperLeg != null && rigRightUpperLeg != null;
            if (!hasRigBones)
            {
                return;
            }

            // The model origin is at the soles in bind pose.
            if (leftFoot != null) ankleHeight = transform.InverseTransformPoint(leftFoot.position).y;
            restHipsPos = rigHips.localPosition;
            restHipsRot = rigHips.localRotation;
            if (rigSpine != null) restSpineRot = rigSpine.localRotation;
            if (rigChest != null) restChestRot = rigChest.localRotation;
            if (rigLeftUpperArm != null) restLeftUpperArmRot = rigLeftUpperArm.localRotation;
            if (rigLeftLowerArm != null) restLeftLowerArmRot = rigLeftLowerArm.localRotation;
            if (rigRightUpperArm != null) restRightUpperArmRot = rigRightUpperArm.localRotation;
            if (rigRightLowerArm != null) restRightLowerArmRot = rigRightLowerArm.localRotation;
            restLeftUpperLegRot = rigLeftUpperLeg.localRotation;
            if (rigLeftLowerLeg != null) restLeftLowerLegRot = rigLeftLowerLeg.localRotation;
            restRightUpperLegRot = rigRightUpperLeg.localRotation;
            if (rigRightLowerLeg != null) restRightLowerLegRot = rigRightLowerLeg.localRotation;
            // The stock two-foot crouch is authored to this 1.75 m rig. Unknown rigs/placeholder bodies
            // retain their own gait instead of solver guesses or apparent crawling.
            crouchRigFits = restHipsPos.y is >= .83f and <= .89f && ankleHeight is > .09f and < .14f
                && (root.lossyScale - Vector3.one).sqrMagnitude < .0001f
                && rigSpine != null && rigSpine.parent == rigHips && rigChest != null && rigChest.parent == rigSpine
                && CrouchLegFits(rigLeftUpperLeg, rigLeftLowerLeg, leftFoot)
                && CrouchLegFits(rigRightUpperLeg, rigRightLowerLeg, rightFoot);
            ApplyRigPose();
        }

        private static bool CrouchLegFits(Transform thigh, Transform shin, Transform foot)
            => shin != null && foot != null && shin.parent == thigh && foot.parent == shin
                && shin.localPosition.magnitude is > .35f and < .42f && foot.localPosition.magnitude is > .34f and < .41f;

        // Appearance only. Control, collider, clearance and camera remain with their existing owners.
        internal bool SupportsCrouchPose => crouchRigFits && ground != null;
        internal void SetCrouchPose(bool enabled) => wantsCrouch = enabled;

        internal bool HasPoleGrip => hasRigBones && rigRightUpperArm != null && rigRightLowerArm != null
            && poleHand != null && poleFingers != null && poleFingers.IsChildOf(poleHand);
        internal bool PoleGripReady => poleGripBlend >= .90f;
        internal bool TryGetPoleGrip(out Vector3 palm)
        {
            bool hasGrip = HasPoleGrip;
            palm = hasGrip ? Vector3.Lerp(poleHand.position, poleFingers.position, .38f) : default;
            return hasGrip;
        }

        internal void SetPoleGripPose(bool active, float dt)
        {
            poleGripBlend = dt > 0f ? Mathf.MoveTowards(poleGripBlend, active ? 1f : 0f, dt * 8f) : 0f;
        }

        public void SetGround(Terrain terrain)
        {
            ground = terrain;
        }

        public void EquipPack(GameObject prefab)
        {
            if (prefab == null || rigChest == null || pack != null) return;
            pack = Instantiate(prefab, rigChest, false).transform;
            pack.localPosition = Vector3.zero;
            pack.localRotation = Quaternion.identity;
        }

        private static Transform FindBone(Transform root, string boneName)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == boneName)
                {
                    return t;
                }
            }
            return null;
        }

        public void SetExertion(float fatigueRatio, float staminaRatio, bool resting, bool insideTent = false)
        {
            exertionLevel = Mathf.Clamp01(Mathf.Max(fatigueRatio, 1f - staminaRatio));
            isResting = resting;
            wantsTentSit = resting && insideTent;
        }

        public void ApplyMotion(Vector3 displacement, bool grounded, float deltaTime, float signedGrade = 0f)
        {
            if (ApplySurfaceSwim(displacement, deltaTime)) return; // no world support IK or foot phase in water
            ClearSurfacePose();
            displacement.y = 0f;
            float distance = displacement.magnitude;
            bool walking = grounded && distance > 0.001f;
            float speed = distance / Mathf.Max(deltaTime, 0.001f);
            float response = 1f - Mathf.Exp(-10f * deltaTime);
            paceBlend = Mathf.Lerp(paceBlend, Mathf.InverseLerp(2.2f, 5.8f, speed), response);
            grade = Mathf.Lerp(grade, walking ? Mathf.Clamp(signedGrade, -0.55f, 0.55f) : 0f, response);
            UpdateCrouchPose(grounded, deltaTime);
            stride = Mathf.Lerp(1.48f, 3.05f, paceBlend) * (1f - Mathf.Abs(grade) * 0.27f);
            // The shorter active crouch step uses this SAME stride for contact reach and phase advance:
            // at a constant blend the support foot still moves back by exactly the walked displacement.
            if (crouchBlend > 0f) stride *= Mathf.Lerp(1f, .75f, Mathf.SmoothStep(0f, 1f, crouchBlend));
            FootfallDue = false;
            if (walking)
            {
                Quaternion facing = Quaternion.LookRotation(displacement, Vector3.up);
                if (tentSitBlend > 0f)
                    tentEntryHeading = Quaternion.RotateTowards(tentEntryHeading, facing, 900f * deltaTime);
                else
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 900f * deltaTime);
                float phaseAfterAdvance = stridePhase + distance / (hasRigBones ? stride : StrideLength);
                FootfallDue = CrossesFootfall(stridePhase, phaseAfterAdvance);
                stridePhase = Mathf.Repeat(phaseAfterAdvance, 1f);
            }

            idleTime += deltaTime;
            walkBlend = Mathf.MoveTowards(walkBlend, walking ? 1f : 0f, deltaTime * 10f);
            restBlend = Mathf.MoveTowards(restBlend, isResting && !walking ? 1f : 0f, deltaTime * 5f);
            UpdateTentSit(grounded && !walking, deltaTime);

            if (usesCustomModel)
            {
                if (hasRigBones)
                {
                    ApplyRigPose();
                }
            }
            else
            {
                ApplyBlockPose();
            }
        }

        // CharacterController exists before the first movement call, but PrototypeRig instantiates
        // the visual BEFORE it adds the walker. Also resolve while its body is hidden in 1P.
        private bool ApplySurfaceSwim(Vector3 displacement, float deltaTime)
        {
            if (!swimOwnerRead)
            {
                swimWalker = GetComponentInParent<PrototypeWalker>(true);
                swimOwnerRead = true;
            }
            if (swimWalker == null) return false;
            if (!swimWalker.IsSurfaceSwimming || !float.IsFinite(swimWalker.SurfaceSwimWaterY))
            {
                // During the real mouth/last egress tick the compact mover can still own
                // the actor without a rendered surface. Hold the last compact local pose,
                // but claim no water height and never ray-plant feet until ordinary Move.
                if (!swimWalker.IsSurfaceSwimMotorFrame) return false;
                FootfallDue = false;
                return true;
            }

            FootfallDue = false;
            // Unsupported rigs get no new pose or ground snapping during the real float.
            if (!TryBindSurfaceSwimRig())
            {
                ClearSurfacePose();
                return true;
            }
            float dt = float.IsFinite(deltaTime) ? Mathf.Clamp(deltaTime, 0f, .060f) : 0f;
            if (!SurfaceSwimPoseActive)
            {
                swimEntryHips = rigHips.localPosition;
                for (int i = 0; i < swimBones.Length; i++) swimEntryRotation[i] = swimBones[i].localRotation;
                SurfaceSwimPoseActive = true;
            }
            walkBlend = restBlend = tentSitBlend = crouchBlend = poleGripBlend = 0f;
            float reported = swimWalker.SurfaceSwimStroke01;
            float desired = float.IsFinite(reported) ? Mathf.Clamp01(reported) : 0f;
            swimDrive = Mathf.Lerp(swimDrive, desired, 1f - Mathf.Exp(-7f * dt));
            swimBlend = Mathf.MoveTowards(swimBlend, 1f, dt * 4.5f);
            swimPhase = Mathf.Repeat(swimPhase + dt * Mathf.Lerp(.66f, 1.08f, swimDrive), 1f);
            float arc = swimPhase * (2f * Mathf.PI);
            float wave = Mathf.Sin(arc);
            displacement.y = 0f;
            if (displacement.sqrMagnitude > .000012f && float.IsFinite(displacement.sqrMagnitude))
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(displacement, Vector3.up), 420f * dt);

            // Head-up survival paddle/tread, not a full racing stroke. A visual-only pelvis drop
            // keeps the torso at the surface of the existing hull without moving the actor collider.
            float waterY = swimWalker.SurfaceSwimWaterY;
            rigHips.localPosition = new Vector3(restHipsPos.x + .012f * wave,
                waterY - transform.position.y - Mathf.Lerp(.33f, .25f, swimDrive),
                restHipsPos.z + Mathf.Lerp(0f, .045f, swimDrive));
            SwimRotation(0, Mathf.Lerp(48f, 55f, swimDrive), 2.5f * wave, 2.7f * wave);
            SwimRotation(1, 5f, -1.5f * wave, -1.5f * wave);
            SwimRotation(2, -2.5f, -2.5f * wave, -1.3f * wave);
            SwimRotation(3, Mathf.Lerp(-30f, -34f, swimDrive), 0f, 0f);
            SwimRotation(4, Mathf.Lerp(-15f, -17f, swimDrive), 0f, 0f);
            SurfaceArm(SwimLeftArm, arc);
            SurfaceArm(SwimRightArm, arc + Mathf.PI);
            SurfaceLeg(SwimLeftLeg, arc + Mathf.PI);
            SurfaceLeg(SwimRightLeg, arc);

            // Stock geometry-matched breathing reference, not a second physics float or camera.
            // Short bounded lean compensation preserves the real tilted head and mounted lamp.
            Vector3 face = swimBones[4].TransformPoint(new Vector3(0f, .024f, .12f));
            float clearance = waterY + SwimMouthAboveWater + .013f * Mathf.Cos(arc * 2f);
            rigHips.position += Vector3.up * Mathf.Clamp(clearance - face.y, -.23f, .23f);
            float blend = Mathf.SmoothStep(0f, 1f, swimBlend);
            rigHips.localPosition = Vector3.Lerp(swimEntryHips, rigHips.localPosition, blend);
            if (blend < 1f)
            {
                // Fold boots before the torso lowers during entry; otherwise an unsupported
                // straight standing leg can briefly sweep down through the shallow shelf.
                float tuck = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(swimBlend * 1.8f));
                for (int i = 0; i < swimBones.Length; i++)
                    swimBones[i].localRotation = Quaternion.Slerp(swimEntryRotation[i], swimBones[i].localRotation,
                        i >= SwimLeftLeg ? tuck : blend);
            }
            if (pack != null)
            {
                // Keep the rigid pack on the jacket and out of the forward stroke.
                pack.localPosition = Vector3.zero;
                pack.localRotation = Quaternion.identity;
            }
            return true;
        }

        private bool TryBindSurfaceSwimRig()
        {
            if (swimBones != null) return swimStockRenderer != null && swimStockMesh != null
                && swimStockRenderer.sharedMesh == swimStockMesh && swimBones[3] != null && swimBones[4] != null;
            if (triedSwimStockRig) return false;
            triedSwimStockRig = true;
            Transform model = transform.Find("Custom Hiker Model");
            if (model == null || !crouchRigFits || rigLeftUpperArm == null || rigLeftLowerArm == null
                || rigRightUpperArm == null || rigRightLowerArm == null) return false;
            Transform neck = FindBone(model, "Neck");
            Transform head = FindBone(model, "Head");
            Transform upperChest = FindBone(model, "UpperChest");
            if (neck == null || head == null || upperChest == null || head.parent != neck
                || neck.parent != upperChest || upperChest.parent != rigChest
                || (head.localPosition - new Vector3(0f, .097092246f, .009358289f)).sqrMagnitude > .00000016f
                || Quaternion.Angle(head.localRotation, Quaternion.identity) > .15f) return false;

            // Exact old stock mesh. This bounded one-time qualification does not install, require,
            // or change the optional lamp; reuse its checked stock digest only. Never fit new faces.
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh = renderer.sharedMesh;
                if (mesh == null || !mesh.isReadable || mesh.vertexCount != 6290 || mesh.subMeshCount != 1
                    || mesh.GetTopology(0) != MeshTopology.Triangles || mesh.GetIndexCount(0) != 35388
                    || ValleyHeadlampWear.PositionKey(mesh.vertices) != ValleyHeadlampWear.StockPositionKey
                    || ValleyHeadlampWear.TriangleKey(mesh.GetIndices(0)) != ValleyHeadlampWear.StockTriangleKey) continue;
                if (swimStockRenderer != null) return false;
                swimStockRenderer = renderer;
                swimStockMesh = mesh;
            }
            if (swimStockRenderer == null) return false;
            swimBones = new[] { rigHips, rigSpine, rigChest, neck, head,
                rigLeftUpperArm, rigLeftLowerArm, rigRightUpperArm, rigRightLowerArm,
                rigLeftUpperLeg, rigLeftLowerLeg, leftFoot, rigRightUpperLeg, rigRightLowerLeg, rightFoot };
            swimBind = new[] { restHipsRot, restSpineRot, restChestRot, neck.localRotation, head.localRotation,
                restLeftUpperArmRot, restLeftLowerArmRot, restRightUpperArmRot, restRightLowerArmRot,
                restLeftUpperLegRot, restLeftLowerLegRot, leftAnkleRest, restRightUpperLegRot, restRightLowerLegRot, rightAnkleRest };
            swimEntryRotation = new Quaternion[swimBones.Length];
            return true;
        }

        private void SwimRotation(int i, float x, float y, float z) =>
            swimBones[i].localRotation = swimBind[i] * Quaternion.Euler(x, y, z);

        private void SurfaceArm(int i, float angle)
        {
            float side = Mathf.Sign(swimBones[i].localPosition.x);
            float stroke = Mathf.Cos(angle);
            float sweep = Mathf.Sin(angle);
            SwimRotation(i, Mathf.Lerp(-88f, -106f, swimDrive) + Mathf.Lerp(23f, 27f, swimDrive) * stroke,
                side * (3f + 9f * sweep), -side * (5f + 9f * sweep));
            SwimRotation(i + 1, -39f - 12f * stroke, side * 4f * sweep, 0f);
        }

        private void SurfaceLeg(int i, float angle)
        {
            float stroke = Mathf.Cos(angle);
            SwimRotation(i, Mathf.Lerp(21f, 18f, swimDrive) + Mathf.Lerp(5f, 8f, swimDrive) * stroke, 0f, 0f);
            SwimRotation(i + 1, Mathf.Lerp(62f, 48f, swimDrive) - 6f * stroke, 0f, 0f);
            SwimRotation(i + 2, Mathf.Lerp(-35f, -31f, swimDrive) + 8f * stroke, 0f, 0f);
        }

        private void ClearSurfacePose()
        {
            if (!SurfaceSwimPoseActive) return;
            SurfaceSwimPoseActive = false;
            swimBlend = swimDrive = swimPhase = 0f;
            // Existing dry ApplyRigPose owns every other bone as before. Only these two were added.
            if (swimBones[3] != null) swimBones[3].localRotation = swimBind[3];
            if (swimBones[4] != null) swimBones[4].localRotation = swimBind[4];
        }

        // Authored stance starts at phase zero for each boot (the other boot is a half-cycle out of phase).
        // Coalesce a very long frame into one current footfall; do not queue old contact sounds.
        internal static bool CrossesFootfall(float phase, float after) =>
            after >= .5f && (phase < .5f || after >= 1f);

        public void ResetPose()
        {
            ClearSurfacePose();
            transform.localRotation = Quaternion.identity;
            walkBlend = 0f;
            idleTime = 0f;
            grade = paceBlend = 0f;
            stride = StrideLength;
            stridePhase = 0f;
            FootfallDue = false;
            exertionLevel = 0f;
            restBlend = 0f;
            wantsCrouch = false;
            crouchBlend = 0f;
            poleGripBlend = 0f;
            isResting = false;
            wantsTentSit = false;
            tentSitBlend = 0f;
            tentEntryHeading = tentHeading = Quaternion.identity;
            if (usesCustomModel)
            {
                if (hasRigBones)
                {
                    ApplyRigPose();
                }
            }
            else
            {
                ApplyBlockPose();
            }
        }

        private void UpdateTentSit(bool settled, float deltaTime)
        {
            Quaternion heading = Quaternion.identity;
            bool fits = wantsTentSit && settled && hasRigBones && rigLeftLowerLeg != null && rigRightLowerLeg != null
                && leftFoot != null && rightFoot != null && rigSpine != null && rigChest != null
                && restHipsPos.y >= .83f && restHipsPos.y <= .89f && ankleHeight > .09f && ankleHeight < .14f
                && ValleyCampsite.TryGetTentSitHeading(transform.position, ground, out heading);
            if (fits && tentSitBlend == 0f)
            {
                tentEntryHeading = transform.rotation;
                tentHeading = heading;
            }
            if (fits || tentSitBlend > 0f)
            {
                tentSitBlend = Mathf.MoveTowards(tentSitBlend, fits ? 1f : 0f, deltaTime * 5f);
                transform.rotation = Quaternion.Slerp(tentEntryHeading, tentHeading, Mathf.SmoothStep(0f, 1f, tentSitBlend));
            }
        }

        private void UpdateCrouchPose(bool grounded, float deltaTime)
        {
            if (!wantsCrouch && crouchBlend == 0f) return;
            // Resting/tent owns its complete existing pose, never a mixed crouch/sit. Unsupported rigs fail closed.
            if (isResting || tentSitBlend > 0f || !SupportsCrouchPose)
            {
                crouchBlend = 0f;
                return;
            }

            if (deltaTime > 0f && float.IsFinite(deltaTime))
                crouchBlend = Mathf.MoveTowards(crouchBlend, wantsCrouch && grounded ? 1f : 0f, deltaTime * 8f);
        }

        private void ApplyRigPose()
        {
            float crouch = Mathf.SmoothStep(0f, 1f, crouchBlend);
            float sit = Mathf.SmoothStep(0f, 1f, tentSitBlend);
            float angle = stridePhase * 2f * Mathf.PI;
            float swing = Mathf.Cos(angle) * walkBlend;
            float bob = -Mathf.Cos(2f * angle) * walkBlend;
            float breath = Mathf.Sin(idleTime * (2.1f + 2.6f * exertionLevel));
            float drop = 0.012f + restBlend * 0.108f + walkBlend * (0.045f + Mathf.Abs(grade) * 0.08f)
                - bob * Mathf.Lerp(0.021f, 0.046f, paceBlend);
            rigHips.localPosition = restHipsPos + new Vector3(
                -0.028f * Mathf.Sin(angle) * walkBlend, -drop, -restBlend * 0.08f);
            if (crouch > 0f)
                rigHips.localPosition += new Vector3(0f, -.32f * crouch, -.083f * crouch);
            if (sit > 0f)
                rigHips.localPosition = Vector3.Lerp(rigHips.localPosition, new Vector3(restHipsPos.x, .22f, .14f), sit);
            rigHips.localRotation = restHipsRot * Quaternion.Euler(0f, swing * 4f, swing * 2f);

            float lean = walkBlend * (5f + 8f * paceBlend + 7f * exertionLevel + 22f * grade);
            if (crouch > 0f)
                lean = Mathf.Lerp(lean, 26f + 6f * grade, crouch);
            if (rigSpine != null)
                rigSpine.localRotation = restSpineRot * Quaternion.Euler(Mathf.Lerp(lean + 24f * restBlend, 61f, sit),
                    -swing * 6f, -swing * 2f);
            if (rigChest != null)
                rigChest.localRotation = restChestRot * Quaternion.Euler(Mathf.Lerp(breath * (1f + 2f * exertionLevel), 5f, sit),
                    -swing * 7f, 0f);
            if (pack != null)
            {
                pack.localPosition = Vector3.up * (bob * .009f + breath * .003f);
                pack.localRotation = Quaternion.Euler(-bob * 1.8f, swing * 2f, -swing * 2.6f);
                // Set the rigid pack down just behind the seat so it does not stick up through the A-frame.
                // Visual only: it remains the same equipped object under the same rig parent.
                if (sit > 0f)
                    pack.SetPositionAndRotation(Vector3.Lerp(pack.position, transform.TransformPoint(new Vector3(0f, .172f, -.52f)), sit),
                        Quaternion.Slerp(pack.rotation, transform.rotation * Quaternion.Euler(90f, 0f, 0f), sit));
            }

            var leftStep = Step(stridePhase);
            var rightStep = Step(Mathf.Repeat(stridePhase + .5f, 1f));
            // Keep world-space terrain foot placement active across flat, transition, slope, and idle states.
            if (ground != null && leftFoot != null && rightFoot != null
                && rigLeftLowerLeg != null && rigRightLowerLeg != null)
            {
                var left = FootTarget(leftStep, -1f, sit, crouch);
                var right = FootTarget(rightStep, 1f, sit, crouch);
                // Lower both hips together if the lower boot would exceed the leg's reach.
                float extra = Mathf.Max(RequiredDrop(rigLeftUpperLeg, rigLeftLowerLeg, leftFoot, left.position),
                    RequiredDrop(rigRightUpperLeg, rigRightLowerLeg, rightFoot, right.position));
                rigHips.position -= Vector3.up * Mathf.Clamp(extra, 0f, .22f);
                PlaceLeg(rigLeftUpperLeg, rigLeftLowerLeg, leftFoot, left,
                    restLeftUpperLegRot, restLeftLowerLegRot, leftAnkleRest);
                PlaceLeg(rigRightUpperLeg, rigRightLowerLeg, rightFoot, right,
                    restRightUpperLegRot, restRightLowerLegRot, rightAnkleRest);
            }
            else
            {
                PoseLeg(leftStep, drop, rigLeftUpperLeg, rigLeftLowerLeg, leftFoot,
                    restLeftUpperLegRot, restLeftLowerLegRot, leftAnkleRest);
                PoseLeg(rightStep, drop, rigRightUpperLeg, rigRightLowerLeg, rightFoot,
                    restRightUpperLegRot, restRightLowerLegRot, rightAnkleRest);
            }
            float arm = swing * (21f + paceBlend * 15f);
            float elbow = -16f - 44f * paceBlend - restBlend * 8f;
            float shoulder = 8f - 32f * restBlend - .65f * lean;
            if (crouch > 0f)
            {
                arm *= Mathf.Lerp(1f, .42f, crouch);
                elbow = Mathf.Lerp(elbow, -43f, crouch);
                shoulder = Mathf.Lerp(shoulder, -10f, crouch);
            }
            if (rigLeftUpperArm != null)
                rigLeftUpperArm.localRotation = restLeftUpperArmRot * Quaternion.Euler(Mathf.Lerp(arm + shoulder, -67f, sit),
                    0f, Mathf.Lerp(16f, -Mathf.Sign(rigLeftUpperArm.localPosition.x) * 30f, sit));
            if (rigRightUpperArm != null)
                rigRightUpperArm.localRotation = restRightUpperArmRot * Quaternion.Euler(Mathf.Lerp(-arm + shoulder, -67f, sit),
                    0f, Mathf.Lerp(-16f, -Mathf.Sign(rigRightUpperArm.localPosition.x) * 30f, sit));
            if (rigLeftLowerArm != null)
                rigLeftLowerArm.localRotation = restLeftLowerArmRot * Quaternion.Euler(Mathf.Lerp(elbow + 8f * swing, -65f, sit), 0f, 0f);
            if (rigRightLowerArm != null)
                rigRightLowerArm.localRotation = restRightLowerArmRot * Quaternion.Euler(Mathf.Lerp(elbow - 8f * swing, -65f, sit), 0f, 0f);
            // A real bent right arm lets the fixed pole meet terrain without pulling the body, feet or left wrist.
            if (poleGripBlend > 0f && sit == 0f && crouch == 0f && !isResting && HasPoleGrip)
            {
                rigRightUpperArm.localRotation = Quaternion.Slerp(rigRightUpperArm.localRotation,
                    restRightUpperArmRot * Quaternion.Euler(-31f - 4f * swing, 0f, -10f), poleGripBlend);
                rigRightLowerArm.localRotation = Quaternion.Slerp(rigRightLowerArm.localRotation,
                    restRightLowerArmRot * Quaternion.Euler(-72f - 4f * swing, 0f, 0f), poleGripBlend);
            }
        }

        private (float forward, float lift, float toe) Step(float phase)
        {
            float stance = Mathf.Lerp(.52f, .27f, paceBlend);
            float swing = Mathf.InverseLerp(stance, 1f, phase);
            float lift = Mathf.Sin(swing * Mathf.PI) * walkBlend;
            float reach = phase < stance ? .5f - phase / stance : Mathf.SmoothStep(-.5f, .5f, swing);
            return (reach * stride * stance * walkBlend + restBlend * .08f,
                lift * (.13f + .16f * paceBlend + .19f * Mathf.Max(0f, grade)),
                lift * (25f - 34f * swing));
        }

        private Pose FootTarget((float forward, float lift, float toe) step, float side, float sit, float crouch)
        {
            // Reference the walker, independent of the pelvis sway. Bias the step uphill.
            float forward = Mathf.Lerp(step.forward - restBlend * .08f + .28f * grade * walkBlend, .34f, sit);
            float sideWidth = Mathf.Lerp(Mathf.Lerp(.15f, .095f, walkBlend), .125f, sit);
            if (crouch > 0f)
            {
                // Only settle a small split stance at idle and reduce swing lift/toe. Keep the moving
                // fore/aft contact derivative and gait phase: shrinking them would slide planted boots.
                forward -= side * .035f * crouch * (1f - walkBlend);
                sideWidth = Mathf.Lerp(sideWidth, Mathf.Lerp(.15f, .13f, walkBlend), crouch);
                step.lift *= Mathf.Lerp(1f, .60f, crouch);
                step.toe *= Mathf.Lerp(1f, .65f, crouch);
            }
            Vector3 point = transform.position + transform.forward * forward
                + transform.right * (side * sideWidth);
            SampleWalkableSurface(point, out float surfaceY, out Vector3 normal);
            point.y = surfaceY
                + ankleHeight / Mathf.Max(.7f, normal.y)
                + Mathf.Lerp(step.lift, .020f, sit); // the thin groundsheet is visual, not a collider
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, normal) * transform.rotation
                * Quaternion.Euler(step.toe * (1f - sit), 0f, 0f);
            return new Pose(point, rotation);
        }

        private void SampleWalkableSurface(Vector3 point, out float surfaceY, out Vector3 normal)
        {
            Transform root = transform.root;
            int mask = Physics.DefaultRaycastLayers & ~(1 << root.gameObject.layer);
            Vector3 origin = new(point.x, transform.position.y + FootRayUp, point.z);
            int hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, footHits,
                FootRayUp + FootRayDown, mask, QueryTriggerInteraction.Ignore);

            bool found = false;
            float bestY = float.NegativeInfinity;
            RaycastHit bestHit = default;
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = footHits[i];
                if (hit.collider == null || hit.distance <= 0.0001f) continue;
                if (hit.collider.transform.IsChildOf(root)) continue;
                if (hit.normal.y < MaxWalkableNormalY) continue;
                if (hit.point.y > bestY)
                {
                    bestY = hit.point.y;
                    bestHit = hit;
                    found = true;
                }
            }

            if (found && bestHit.collider is not TerrainCollider)
            {
                surfaceY = bestHit.point.y;
                normal = bestHit.normal.normalized;
                return;
            }

            Vector3 ahead = transform.forward * .20f;
            Vector3 across = transform.right * .10f;
            float height = ground.SampleHeight(point);
            float along = (ground.SampleHeight(point + ahead) - height) / .20f;
            float cross = (ground.SampleHeight(point + across) - ground.SampleHeight(point - across)) / .20f;
            normal = (Vector3.up - transform.forward * along - transform.right * cross).normalized;
            surfaceY = ground.transform.position.y + height;
        }

        private static float RequiredDrop(Transform thigh, Transform shin, Transform foot, Vector3 target)
        {
            Vector3 offset = thigh.position - target;
            float length = shin.localPosition.magnitude + foot.localPosition.magnitude - .003f;
            return offset.y - Mathf.Sqrt(Mathf.Max(0f, length * length - offset.x * offset.x - offset.z * offset.z));
        }

        private void PlaceLeg(Transform thigh, Transform shin, Transform foot, Pose target,
            Quaternion hipRest, Quaternion kneeRest, Quaternion ankleRest)
        {
            // Solve in world space using full bone lengths, including the rig's lateral offsets.
            Vector3 delta = target.position - thigh.position;
            float upper = shin.localPosition.magnitude;
            float lower = foot.localPosition.magnitude;
            float span = Mathf.Clamp(delta.magnitude, Mathf.Abs(upper - lower) + .001f, upper + lower - .001f);
            float along = (upper * upper - lower * lower + span * span) / (2f * span);
            Vector3 bend = Vector3.ProjectOnPlane(transform.forward, delta).normalized;
            Vector3 knee = delta.normalized * along + bend * Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            thigh.localRotation = hipRest;
            shin.localRotation = kneeRest;
            thigh.rotation = Quaternion.FromToRotation(shin.position - thigh.position, knee) * thigh.rotation;
            shin.rotation = Quaternion.FromToRotation(foot.position - shin.position, target.position - shin.position) * shin.rotation;
            foot.rotation = target.rotation * hipRest * kneeRest * ankleRest;
        }

        private void PoseLeg((float forward, float lift, float toe) step, float drop,
            Transform thigh, Transform shin, Transform foot,
            Quaternion hipRest, Quaternion kneeRest, Quaternion ankleRest)
        {
            if (shin == null || foot == null) return;
            float forward = step.forward;
            float upper = Mathf.Abs(shin.localPosition.y);
            float lower = Mathf.Abs(foot.localPosition.y);
            // Measure the ground under each boot, including when standing across a slope.
            float rise = forward * grade;
            float pitch = Mathf.Asin(grade);
            if (ground != null)
            {
                Vector3 point = thigh.position + transform.forward * forward;
                float y = ground.SampleHeight(point);
                rise = Mathf.Clamp(y - ground.SampleHeight(transform.position), -.25f, .25f);
                pitch = Mathf.Atan2(ground.SampleHeight(point + transform.forward * .18f) - y, .18f);
            }
            float down = upper + lower - drop - rise - step.lift;
            float span = Mathf.Clamp(Mathf.Sqrt(down * down + forward * forward),
                Mathf.Abs(upper - lower) + .001f, upper + lower - .001f);
            float bend = Mathf.Acos(Mathf.Clamp((span * span - upper * upper - lower * lower)
                / (2f * upper * lower), -1f, 1f));
            float hip = -Mathf.Atan2(forward, down) - Mathf.Atan2(lower * Mathf.Sin(bend), upper + lower * Mathf.Cos(bend));
            float inward = (thigh == rigLeftUpperLeg ? 1f : -1f) * 5f * walkBlend;
            thigh.localRotation = hipRest * Quaternion.Euler(hip * Mathf.Rad2Deg, 0f, inward);
            shin.localRotation = kneeRest * Quaternion.Euler(bend * Mathf.Rad2Deg, 0f, 0f);
            float toe = step.toe - pitch * Mathf.Rad2Deg;
            foot.localRotation = ankleRest * Quaternion.Euler(toe - (hip + bend) * Mathf.Rad2Deg, 0f, 0f);
        }

        private void ApplyBlockPose()
        {
            float step = Mathf.Sin(stridePhase * Mathf.PI * 2f) * walkBlend;
            float leanForward = exertionLevel * 10f * walkBlend + restBlend * 14f;
            leftLeg.localRotation = Quaternion.Euler(step * 33f - restBlend * 32f, 0f, 0f);
            rightLeg.localRotation = Quaternion.Euler(-step * 33f - restBlend * 32f, 0f, 0f);
            leftArm.localRotation = Quaternion.Euler(-step * 25f + restBlend * 18f, 0f, 0f);
            rightArm.localRotation = Quaternion.Euler(step * 25f + restBlend * 18f, 0f, 0f);

            float breathSpeed = Mathf.Lerp(2f, 4.6f, exertionLevel);
            float breathAmp = Mathf.Lerp(0.009f, 0.024f, exertionLevel);
            float bob = Mathf.Abs(step) * 0.025f + Mathf.Sin(idleTime * breathSpeed) * breathAmp * (1f - walkBlend);
            upperBody.localPosition = Vector3.up * (0.88f - restBlend * 0.16f + bob);
            upperBody.localRotation = Quaternion.Euler(leanForward, 0f, 0f);
        }

        private Transform CreateArm(string label, float x)
        {
            Transform arm = CreateJoint(label, upperBody, new Vector3(x, 0.46f, 0f));
            CreatePart("Sleeve", arm, new Vector3(0f, -0.21f, 0f), new Vector3(0.16f, 0.44f, 0.18f), Jacket);
            CreatePart("Hand", arm, new Vector3(0f, -0.46f, 0f), new Vector3(0.13f, 0.14f, 0.15f), Skin);
            return arm;
        }

        private Transform CreateLeg(string label, float x)
        {
            Transform leg = CreateJoint(label, transform, new Vector3(x, 0.86f, 0f));
            CreatePart("Trouser Leg", leg, new Vector3(0f, -0.34f, 0f), new Vector3(0.22f, 0.66f, 0.23f), Trousers);
            CreatePart("Boot", leg, new Vector3(0f, -0.70f, 0.07f), new Vector3(0.23f, 0.20f, 0.36f), Boots);
            return leg;
        }

        private static Transform CreateJoint(string label, Transform parent, Vector3 position)
        {
            Transform joint = new GameObject(label).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        private void CreatePart(string label, Transform parent, Vector3 position, Vector3 size, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = label;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;

            Collider collider = part.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);

            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            var properties = new MaterialPropertyBlock();
            properties.SetColor(BaseColor, color);
            renderer.SetPropertyBlock(properties);
        }
    }
}
