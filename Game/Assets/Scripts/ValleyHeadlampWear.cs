using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // Independent, optional worn artwork for the exact original Trekker. No light, input, battery,
    // camera owner, collider or gameplay state. The existing visual root naturally hides in 1P/wrist.
    public sealed class ValleyHeadlampWear : MonoBehaviour
    {
        internal const string ResourceName = "ValleyTrail_ForeheadLamp";
        internal const string WornName = "ValleyTrail Worn Headlamp";
        internal static readonly Vector3 HeadLocalMount = new(0f, .107f, .101398469f);
        private static readonly Vector3 StockHeadNativeLocal = new(0f, .097092246f, .009358289f);
        private static readonly Vector3 StockHeadBind = new(0f, 1.5733623f, .03158422f);
        private static readonly Vector3 StockNeckBind = new(0f, 1.47627005f, .02222594f);
        private const int StockVertexCount = 6290;
        private const int StockIndexCount = 35388;
        private const int StockJointCount = 24;
        private const int LampIndexCount = 468 * 3;

        // Computed offline from exact published hiker_trekker.glb SHA 5bef228b..., with the installed
        // glTFast native X reflection and normalized zero. Exact old geometry, not a guessed new rig.
        internal const ulong StockPositionKey = 0x5dd17a03149b0c46UL;
        internal const ulong StockTriangleKey = 0x31d1c9986c55b963UL;
        private const ulong FingerprintOffset = 14695981039346656037UL;
        private const ulong FingerprintPrime = 1099511628211UL;
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private static readonly int GltfEmission = Shader.PropertyToID("emissiveFactor");

        private PrototypeHikerVisual owner;
        private Transform stock, neck, head;
        private SkinnedMeshRenderer donor;
        private Mesh originalMesh;
        private MeshRenderer[] fittedRenderers;

        public bool IsFitted => owner != null && stock != null && stock.parent == owner.transform
            && donor != null && originalMesh != null && donor.sharedMesh == originalMesh
            && head != null && neck != null && head.parent == neck && transform.parent == head;

        internal static ValleyHeadlampWear TryInstall(PrototypeHikerVisual hiker, GameObject sourcePrefab)
        {
            if (hiker == null || sourcePrefab == null || GraphicsSettings.currentRenderPipeline == null) return null;
            Transform model = hiker.transform.Find("Custom Hiker Model");
            if (model == null || (model.lossyScale - Vector3.one).sqrMagnitude > .0001f) return null;

            Mesh sourceMesh = null;
            foreach (SkinnedMeshRenderer r in sourcePrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (!LooksLikeStock(r.sharedMesh)) continue;
                if (sourceMesh != null) return null;
                sourceMesh = r.sharedMesh;
            }
            if (sourceMesh == null) return null;

            SkinnedMeshRenderer bodyRenderer = null;
            foreach (SkinnedMeshRenderer r in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (r.sharedMesh != sourceMesh) continue; // exact native asset object shared by the original clone
                if (bodyRenderer != null) return null;
                bodyRenderer = r;
            }
            if (bodyRenderer == null || !TryReadStockRig(bodyRenderer, model, sourceMesh, out Transform head, out Transform neck)
                || head.Find(WornName) != null) return null;

            GameObject meshPrefab = Resources.Load<GameObject>(ResourceName);
            if (meshPrefab == null || !IsValidLampAsset(meshPrefab)) return null;

            GameObject node = Instantiate(meshPrefab, head, false);
            node.name = WornName;
            node.hideFlags = HideFlags.DontSave;
            node.transform.SetLocalPositionAndRotation(HeadLocalMount, Quaternion.identity);
            node.transform.localScale = Vector3.one;
            foreach (Transform t in node.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = bodyRenderer.gameObject.layer;
            var wear = node.AddComponent<ValleyHeadlampWear>();
            wear.owner = hiker;
            wear.stock = model;
            wear.head = head;
            wear.neck = neck;
            wear.donor = bodyRenderer;
            wear.originalMesh = sourceMesh;
            wear.fittedRenderers = node.GetComponentsInChildren<MeshRenderer>(true);
            foreach (MeshRenderer r in wear.fittedRenderers) r.shadowCastingMode = ShadowCastingMode.Off;
            wear.Render(wear.IsFitted && node.activeInHierarchy);
            return wear;
        }

        private static bool LooksLikeStock(Mesh mesh) => mesh != null && mesh.isReadable
            && mesh.vertexCount == StockVertexCount && mesh.subMeshCount == 1
            && mesh.GetTopology(0) == MeshTopology.Triangles && mesh.GetIndexCount(0) == StockIndexCount;

        private static bool TryReadStockRig(SkinnedMeshRenderer renderer, Transform model, Mesh mesh,
            out Transform head, out Transform neck)
        {
            head = null;
            neck = null;
            Transform[] bones = renderer.bones;
            Matrix4x4[] poses = mesh.bindposes;
            if (bones.Length != StockJointCount || poses.Length != StockJointCount) return false;
            int headIndex = -1, neckIndex = -1;
            for (int i = 0; i < bones.Length; i++)
            {
                Transform t = bones[i];
                if (t == null || !t.IsChildOf(model)) return false;
                if (t.name == "Head")
                {
                    if (headIndex >= 0 || !MatchesBind(poses[i], StockHeadBind)) return false;
                    headIndex = i;
                    head = t;
                }
                if (t.name == "Neck")
                {
                    if (neckIndex >= 0 || !MatchesBind(poses[i], StockNeckBind)) return false;
                    neckIndex = i;
                    neck = t;
                }
            }
            if (head == null || neck == null || head.parent != neck
                || (head.localPosition - StockHeadNativeLocal).sqrMagnitude > .00000016f
                || Quaternion.Angle(head.localRotation, Quaternion.identity) > .15f
                || (head.lossyScale - Vector3.one).sqrMagnitude > .0001f) return false;

            // One bounded fingerprint at install, never per frame. The known single-primitive stock
            // importer preserves accessor position order. Sorting only the 3 indices ignores handedness.
            Vector3[] vertices = mesh.vertices;
            if (PositionKey(vertices) != StockPositionKey || TriangleKey(mesh.GetIndices(0)) != StockTriangleKey)
                return false;
            BoneWeight[] weights = mesh.boneWeights;
            if (weights.Length != vertices.Length) return false;
            int band = 0;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = vertices[i] - StockHeadBind;
                if (p.y < .078f || p.y > .142f || Mathf.Abs(p.x) > .16f || Mathf.Abs(p.z) > .19f) continue;
                BoneWeight b = weights[i];
                float w = (b.boneIndex0 == headIndex ? b.weight0 : 0f) + (b.boneIndex1 == headIndex ? b.weight1 : 0f)
                    + (b.boneIndex2 == headIndex ? b.weight2 : 0f) + (b.boneIndex3 == headIndex ? b.weight3 : 0f);
                if (!(w > .999f)) return false; // exact rigid forehead/hair region used by the original fit
                band++;
            }
            return band >= 100;
        }

        private static bool MatchesBind(Matrix4x4 pose, Vector3 modelOrigin)
        {
            Matrix4x4 expected = Matrix4x4.Translate(-modelOrigin);
            for (int i = 0; i < 16; i++)
                if (!(Mathf.Abs(pose[i] - expected[i]) < .0005f)) return false;
            return true;
        }

        internal static ulong PositionKey(Vector3[] vertices)
        {
            ulong h = FingerprintOffset;
            foreach (Vector3 p in vertices)
            {
                h = Add(h, Word(p.x));
                h = Add(h, Word(p.y));
                h = Add(h, Word(p.z));
            }
            return h;
        }

        internal static ulong TriangleKey(int[] indices)
        {
            if (indices.Length % 3 != 0) return 0;
            ulong h = FingerprintOffset;
            for (int i = 0; i < indices.Length; i += 3)
            {
                int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                if (a > b) (a, b) = (b, a);
                if (b > c) (b, c) = (c, b);
                if (a > b) (a, b) = (b, a);
                h = Add(Add(Add(h, (uint)a), (uint)b), (uint)c);
            }
            return h;
        }

        private static uint Word(float f) => f == 0f ? 0U : unchecked((uint)System.BitConverter.SingleToInt32Bits(f));
        private static ulong Add(ulong h, uint word) => unchecked((h ^ word) * FingerprintPrime);

        private static bool IsValidLampAsset(GameObject prefab)
        {
            if (prefab.GetComponentInChildren<Collider>(true) != null || prefab.GetComponentInChildren<Light>(true) != null
                || prefab.GetComponentInChildren<Camera>(true) != null || prefab.GetComponentInChildren<AudioSource>(true) != null
                || prefab.GetComponentInChildren<SkinnedMeshRenderer>(true) != null) return false;
            var display = prefab.GetComponentsInChildren<MeshRenderer>(true);
            if (display.Length == 0 || display.Length > 3) return false;
            int indexCount = 0, materialSlots = 0;
            foreach (MeshRenderer r in display)
            {
                var f = r.GetComponent<MeshFilter>();
                Mesh mesh = f != null ? f.sharedMesh : null;
                Material[] materials = r.sharedMaterials;
                if (mesh == null || mesh.subMeshCount != materials.Length) return false;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material m = materials[i];
                    if (m == null || m.shader == null || !m.shader.isSupported || m.IsKeywordEnabled("_EMISSION") || m.IsKeywordEnabled("_EMISSIVE")
                        || HasVisibleEmission(m, Emission) || HasVisibleEmission(m, GltfEmission)
                        || mesh.GetTopology(i) != MeshTopology.Triangles) return false;
                    indexCount += (int)mesh.GetIndexCount(i);
                    materialSlots++;
                }
            }
            return indexCount == LampIndexCount && materialSlots == 3;
        }

        private static bool HasVisibleEmission(Material material, int property)
        {
            if (!material.HasProperty(property)) return false;
            Color value = material.GetColor(property);
            return value.r > .0001f || value.g > .0001f || value.b > .0001f;
        }

        private void Render(bool visible)
        {
            if (fittedRenderers == null) return;
            foreach (MeshRenderer r in fittedRenderers)
                if (r != null) r.enabled = visible;
        }

        private void OnEnable() => Render(IsFitted);
        private void OnDisable() => Render(false);
        private void LateUpdate()
        {
            // If a scene swaps out the original donor in place, don't retain a floating stale lamp.
            // No allocations, no body changes and no effect on the independent functional lamp.
            if (IsFitted) return;
            Render(false);
            Destroy(gameObject);
        }
    }
}
