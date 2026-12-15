using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class PrototypeHikerVisual : MonoBehaviour
    {
        private const float StrideLength = 1.6f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Jacket = new(0.94f, 0.39f, 0.13f);
        private static readonly Color Trousers = new(0.13f, 0.24f, 0.29f);
        private static readonly Color Boots = new(0.16f, 0.12f, 0.11f);
        private static readonly Color Skin = new(0.76f, 0.52f, 0.35f);
        private static readonly Color Pack = new(0.17f, 0.46f, 0.43f);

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
        private float stridePhase;
        private float idleTime;
        private float walkBlend;
        private float exertionLevel;
        private float restBlend;
        private bool isResting;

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
            rigLeftUpperLeg = FindBone(root, "LeftUpperLeg");
            rigLeftLowerLeg = FindBone(root, "LeftLowerLeg");
            rigRightUpperLeg = FindBone(root, "RightUpperLeg");
            rigRightLowerLeg = FindBone(root, "RightLowerLeg");

            hasRigBones = rigHips != null && rigLeftUpperLeg != null && rigRightUpperLeg != null;
            if (!hasRigBones)
            {
                return;
            }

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
            ApplyRigPose();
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

        public void SetExertion(float fatigueRatio, float staminaRatio, bool resting)
        {
            exertionLevel = Mathf.Clamp01(Mathf.Max(fatigueRatio, 1f - staminaRatio));
            isResting = resting;
        }

        public void ApplyMotion(Vector3 displacement, bool grounded, float deltaTime, float signedGrade = 0f)
        {
            displacement.y = 0f;
            float distance = displacement.magnitude;
            bool walking = grounded && distance > 0.001f;
            float speed = distance / Mathf.Max(deltaTime, 0.001f);
            float response = 1f - Mathf.Exp(-10f * deltaTime);
            paceBlend = Mathf.Lerp(paceBlend, Mathf.InverseLerp(2.2f, 5.8f, speed), response);
            grade = Mathf.Lerp(grade, walking ? Mathf.Clamp(signedGrade, -0.55f, 0.55f) : 0f, response);
            stride = Mathf.Lerp(1.48f, 3.05f, paceBlend) * (1f - Mathf.Abs(grade) * 0.27f);
            if (walking)
            {
                Quaternion facing = Quaternion.LookRotation(displacement, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 900f * deltaTime);
                stridePhase = Mathf.Repeat(stridePhase + distance / (hasRigBones ? stride : StrideLength), 1f);
            }

            idleTime += deltaTime;
            walkBlend = Mathf.MoveTowards(walkBlend, walking ? 1f : 0f, deltaTime * 10f);
            restBlend = Mathf.MoveTowards(restBlend, isResting && !walking ? 1f : 0f, deltaTime * 5f);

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

        public void ResetPose()
        {
            transform.localRotation = Quaternion.identity;
            walkBlend = 0f;
            idleTime = 0f;
            grade = paceBlend = 0f;
            stride = StrideLength;
            stridePhase = 0f;
            exertionLevel = 0f;
            restBlend = 0f;
            isResting = false;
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

        private void ApplyRigPose()
        {
            float angle = stridePhase * 2f * Mathf.PI;
            float swing = Mathf.Cos(angle) * walkBlend;
            float bob = -Mathf.Cos(2f * angle) * walkBlend;
            float breath = Mathf.Sin(idleTime * (2.1f + 2.6f * exertionLevel));
            float drop = 0.012f + restBlend * 0.108f + walkBlend * (0.045f + Mathf.Abs(grade) * 0.08f)
                - bob * Mathf.Lerp(0.021f, 0.046f, paceBlend);
            rigHips.localPosition = restHipsPos + new Vector3(
                -0.028f * Mathf.Sin(angle) * walkBlend, -drop, -restBlend * 0.08f);
            rigHips.localRotation = restHipsRot * Quaternion.Euler(0f, swing * 4f, swing * 2f);

            float lean = walkBlend * (5f + 8f * paceBlend + 7f * exertionLevel + 22f * grade);
            if (rigSpine != null)
                rigSpine.localRotation = restSpineRot * Quaternion.Euler(lean + 24f * restBlend, -swing * 6f, -swing * 2f);
            if (rigChest != null)
                rigChest.localRotation = restChestRot * Quaternion.Euler(breath * (1f + 2f * exertionLevel), -swing * 7f, 0f);
            if (pack != null)
            {
                pack.localPosition = Vector3.up * (bob * .009f + breath * .003f);
                pack.localRotation = Quaternion.Euler(-bob * 1.8f, swing * 2f, -swing * 2.6f);
            }

            PoseLeg(stridePhase, drop, rigLeftUpperLeg, rigLeftLowerLeg, leftFoot,
                restLeftUpperLegRot, restLeftLowerLegRot, leftAnkleRest);
            PoseLeg(Mathf.Repeat(stridePhase + .5f, 1f), drop, rigRightUpperLeg, rigRightLowerLeg, rightFoot,
                restRightUpperLegRot, restRightLowerLegRot, rightAnkleRest);
            float arm = swing * (21f + paceBlend * 15f);
            float elbow = -16f - 44f * paceBlend - restBlend * 8f;
            float shoulder = 8f - 32f * restBlend - .65f * lean;
            if (rigLeftUpperArm != null)
                rigLeftUpperArm.localRotation = restLeftUpperArmRot * Quaternion.Euler(arm + shoulder, 0f, 16f);
            if (rigRightUpperArm != null)
                rigRightUpperArm.localRotation = restRightUpperArmRot * Quaternion.Euler(-arm + shoulder, 0f, -16f);
            if (rigLeftLowerArm != null)
                rigLeftLowerArm.localRotation = restLeftLowerArmRot * Quaternion.Euler(elbow + 8f * swing, 0f, 0f);
            if (rigRightLowerArm != null)
                rigRightLowerArm.localRotation = restRightLowerArmRot * Quaternion.Euler(elbow - 8f * swing, 0f, 0f);
        }

        private void PoseLeg(float phase, float drop, Transform thigh, Transform shin, Transform foot,
            Quaternion hipRest, Quaternion kneeRest, Quaternion ankleRest)
        {
            if (shin == null || foot == null) return;
            // Move the planted boot backwards at travel speed, then lift and swing it forward.
            float stance = Mathf.Lerp(.52f, .27f, paceBlend);
            float swing = Mathf.InverseLerp(stance, 1f, phase);
            float lift = Mathf.Sin(swing * Mathf.PI) * walkBlend;
            float reach = phase < stance ? .5f - phase / stance : Mathf.SmoothStep(-.5f, .5f, swing);
            float forward = reach * stride * stance * walkBlend + restBlend * .08f;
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
            float down = upper + lower - drop - rise
                - lift * (.13f + .16f * paceBlend + .19f * Mathf.Max(0f, grade));
            float span = Mathf.Clamp(Mathf.Sqrt(down * down + forward * forward),
                Mathf.Abs(upper - lower) + .001f, upper + lower - .001f);
            float bend = Mathf.Acos(Mathf.Clamp((span * span - upper * upper - lower * lower)
                / (2f * upper * lower), -1f, 1f));
            float hip = -Mathf.Atan2(forward, down) - Mathf.Atan2(lower * Mathf.Sin(bend), upper + lower * Mathf.Cos(bend));
            float inward = (thigh == rigLeftUpperLeg ? 1f : -1f) * 5f * walkBlend;
            thigh.localRotation = hipRest * Quaternion.Euler(hip * Mathf.Rad2Deg, 0f, inward);
            shin.localRotation = kneeRest * Quaternion.Euler(bend * Mathf.Rad2Deg, 0f, 0f);
            float toe = lift * (25f - 34f * swing) - pitch * Mathf.Rad2Deg;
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
