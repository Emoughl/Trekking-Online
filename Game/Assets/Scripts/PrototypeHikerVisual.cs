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

        public void ApplyMotion(Vector3 displacement, bool grounded, float deltaTime)
        {
            displacement.y = 0f;
            float distance = displacement.magnitude;
            bool walking = grounded && distance > 0.001f;
            if (walking)
            {
                Quaternion facing = Quaternion.LookRotation(displacement, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 900f * deltaTime);
                stridePhase = Mathf.Repeat(stridePhase + distance / StrideLength, 1f);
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
            float rad = stridePhase * Mathf.PI * 2f;
            float sinStep = Mathf.Sin(rad) * walkBlend;
            float leftKneeBend = Mathf.Max(0f, Mathf.Cos(rad)) * 34f * walkBlend + restBlend * 32f;
            float rightKneeBend = Mathf.Max(0f, -Mathf.Cos(rad)) * 34f * walkBlend + restBlend * 32f;

            float breathSpeed = Mathf.Lerp(2.0f, 4.8f, exertionLevel);
            float breathWave = Mathf.Sin(idleTime * breathSpeed);
            float breathAmp = Mathf.Lerp(0.006f, 0.018f, exertionLevel) * (1f - walkBlend);
            float walkBob = Mathf.Abs(sinStep) * 0.022f;

            rigHips.localPosition = restHipsPos + Vector3.up * (walkBob - restBlend * 0.14f + breathAmp);
            rigHips.localRotation = restHipsRot * Quaternion.Euler(restBlend * 8f, sinStep * 4f, 0f);

            float forwardLean = exertionLevel * 9f * walkBlend + restBlend * 14f;
            if (rigSpine != null)
            {
                rigSpine.localRotation = restSpineRot * Quaternion.Euler(forwardLean, -sinStep * 3f, 0f);
            }
            if (rigChest != null)
            {
                float breathPitch = breathWave * Mathf.Lerp(1.2f, 3.6f, exertionLevel) * (1f - walkBlend);
                rigChest.localRotation = restChestRot * Quaternion.Euler(breathPitch, -sinStep * 2.5f, 0f);
            }

            // Legs: negative X pitch swings thigh forward (+Z), positive X bends knee backward.
            rigLeftUpperLeg.localRotation = restLeftUpperLegRot * Quaternion.Euler(-sinStep * 28f - restBlend * 22f, 0f, 0f);
            rigRightUpperLeg.localRotation = restRightUpperLegRot * Quaternion.Euler(sinStep * 28f - restBlend * 22f, 0f, 0f);
            if (rigLeftLowerLeg != null)
            {
                rigLeftLowerLeg.localRotation = restLeftLowerLegRot * Quaternion.Euler(leftKneeBend, 0f, 0f);
            }
            if (rigRightLowerLeg != null)
            {
                rigRightLowerLeg.localRotation = restRightLowerLegRot * Quaternion.Euler(rightKneeBend, 0f, 0f);
            }

            // Arms: gently relax A-pose arms downward toward sides and swing opposite to legs.
            if (rigLeftUpperArm != null)
            {
                rigLeftUpperArm.localRotation = restLeftUpperArmRot * Quaternion.Euler(sinStep * 22f + restBlend * 14f, 0f, 16f);
            }
            if (rigRightUpperArm != null)
            {
                rigRightUpperArm.localRotation = restRightUpperArmRot * Quaternion.Euler(-sinStep * 22f + restBlend * 14f, 0f, -16f);
            }
            if (rigLeftLowerArm != null)
            {
                float elbow = -14f - Mathf.Max(0f, -sinStep) * 18f - restBlend * 16f;
                rigLeftLowerArm.localRotation = restLeftLowerArmRot * Quaternion.Euler(elbow, 0f, 0f);
            }
            if (rigRightLowerArm != null)
            {
                float elbow = -14f - Mathf.Max(0f, sinStep) * 18f - restBlend * 16f;
                rigRightLowerArm.localRotation = restRightLowerArmRot * Quaternion.Euler(elbow, 0f, 0f);
            }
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
