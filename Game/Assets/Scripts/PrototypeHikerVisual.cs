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
        private Material material;
        private bool usesCustomModel;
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
            if (!usesCustomModel)
            {
                ApplyPose();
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
            if (!usesCustomModel)
            {
                ApplyPose();
            }
        }

        private void ApplyPose()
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
