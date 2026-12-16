using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // A sleeve-to-collar third-person overjacket, not an enable/tint of the stock face, hands, pack or materials.
    // The shared stock skeleton drives a separate small mesh; the normal first-person hide owner stays unchanged.
    public sealed class ValleyRainShellVisual : MonoBehaviour
    {
        private const float BindTolerance = .001f;

        private static readonly string[] BoneNames = { "Hips", "Spine", "Chest", "UpperChest", "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand", "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand" };
        private static readonly Vector3[] StockBind = {
            new(0f, 0.8644719f, 0.0175468f),
            new(0f, 0.9814505f, 0.0175468f),
            new(0f, 1.1885027f, 0.0198864f),
            new(0f, 1.3358957f, 0.0175468f),
            new(-0.0503008f, 1.4306484f, 0.0198864f),
            new(-0.1672794f, 1.3768382f, 0.0116979f),
            new(-0.2889372f, 1.1697861f, -0.0093583f),
            new(-0.3871992f, 0.9311497f, 0.0304144f),
            new(0.0503008f, 1.4306484f, 0.0198864f),
            new(0.1672794f, 1.3768382f, 0.0116979f),
            new(0.2889372f, 1.1697861f, -0.0093583f),
            new(0.3871992f, 0.9311497f, 0.0304144f)
        };
        private static readonly int[] BoneParents = { -1, 0, 1, 2, 3, 4, 5, 6, 3, 8, 9, 10 };
        private SkinnedMeshRenderer donor, shell;
        private Mesh nativeDonor, mantle;
        private Transform[] fittedBones;
        private Material[] cloth;

        public bool HasFittingMesh
        {
            get
            {
                if (this == null || !gameObject.activeSelf || donor == null || donor.sharedMesh != nativeDonor
                    || shell == null || mantle == null || shell.sharedMesh != mantle || shell.transform.parent != donor.transform
                    || cloth == null || cloth[0] == null || cloth[1] == null || cloth[2] == null || fittedBones == null)
                    return false;
                for (int i = 0; i < fittedBones.Length; i++)
                {
                    int parent = BoneParents[i];
                    if (fittedBones[i] == null || (parent >= 0 && fittedBones[i].parent != fittedBones[parent]))
                        return false;
                }
                return true;
            }
        }

        // Camera mode deliberately deactivates the hiker hierarchy in 1P; the installed worn state stays real.
        public bool IsInstalledWorn => HasFittingMesh && shell.enabled;

        public bool SetWorn(bool worn)
        {
            if (!HasFittingMesh)
            {
                if (shell != null) shell.enabled = false;
                return false;
            }
            shell.enabled = worn;
            return shell.enabled == worn;
        }

        public static ValleyRainShellVisual TryCreate(PrototypeHikerVisual hiker)
        {
            if (hiker == null) return null;
            Transform stock = hiker.transform.Find("Custom Hiker Model");
            if (stock == null) return null;
            SkinnedMeshRenderer renderer = null;
            foreach (SkinnedMeshRenderer possible in stock.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh sm = possible.sharedMesh;
                if (sm == null || sm.vertexCount != 6290 || sm.subMeshCount != 1 || sm.bindposes.Length < 3) continue;
                if (renderer != null) return null;
                renderer = possible;
            }
            if (renderer == null || renderer.transform.Find("Fitted Storm Overjacket") != null) return null;
            Mesh donorMesh = renderer.sharedMesh;
            Transform[] original = renderer.bones;
            Matrix4x4[] bind = donorMesh.bindposes;
            if (original == null || original.Length != bind.Length) return null;

            var bones = new Transform[BoneNames.Length];
            var poses = new Matrix4x4[BoneNames.Length];
            for (int j = 0; j < BoneNames.Length; j++)
            {
                for (int i = 0; i < original.Length; i++)
                {
                    Transform b = original[i];
                    if (b == null || b.name != BoneNames[j]) continue;
                    if (bones[j] != null || !b.IsChildOf(stock) || !MatchesStockBind(bind[i], StockBind[j])) return null;
                    bones[j] = b;
                    poses[j] = bind[i];
                }
                if (bones[j] == null) return null;
            }
            for (int i = 0; i < bones.Length; i++)
                if (BoneParents[i] >= 0 && bones[i].parent != bones[BoneParents[i]]) return null;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null || !shader.isSupported) return null;

            Mesh mesh;
            try { mesh = ReadFittedMesh(poses); }
            catch (Exception e) when (e is IOException || e is FormatException) { return null; }
            if (mesh == null) return null;

            GameObject node = new("Fitted Storm Overjacket") { layer = renderer.gameObject.layer, hideFlags = HideFlags.DontSave };
            node.transform.SetParent(renderer.transform, false);
            ValleyRainShellVisual fit = node.AddComponent<ValleyRainShellVisual>();
            fit.donor = renderer;
            fit.nativeDonor = donorMesh;
            fit.mantle = mesh;
            fit.fittedBones = bones;
            fit.cloth = new[] {
                Cloth(shader, "Slate weatherproof weave", new Color32(112,137,151,255), .29f),
                Cloth(shader, "Folded collar, wind flap and cuffs", new Color32(78,101,116,255), .24f),
                Cloth(shader, "Muted ochre cording", new Color32(194,171,112,255), .24f)
            };
            SkinnedMeshRenderer outer = node.AddComponent<SkinnedMeshRenderer>();
            outer.enabled = false; // Off until control and weather confirm a real fitted wear request.
            outer.sharedMesh = mesh;
            outer.bones = bones;
            outer.rootBone = renderer.rootBone;
            outer.sharedMaterials = fit.cloth;
            outer.quality = SkinQuality.Bone4;
            outer.localBounds = renderer.localBounds;
            // Additional cloth is a thin attached surface, not a detached caster on the real backpack.
            outer.shadowCastingMode = ShadowCastingMode.Off;
            outer.receiveShadows = renderer.receiveShadows;
            fit.shell = outer;
            return fit;
        }

        private static Material Cloth(Shader shader, string label, Color color, float smoothness)
        {
            var m = new Material(shader) { name = "Fitted storm overjacket · " + label, hideFlags = HideFlags.DontSave };
            m.SetColor("_BaseColor", QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", smoothness);
            return m;
        }

        private static bool MatchesStockBind(Matrix4x4 matrix, Vector3 origin)
        {
            Matrix4x4 expected = Matrix4x4.Translate(-origin);
            for (int i = 0; i < 16; i++)
                if (!(Mathf.Abs(matrix[i] - expected[i]) <= BindTolerance)) return false;
            return true;
        }

        private static Vector3 Point(BinaryReader reader, float reciprocal)
            => new(reader.ReadInt16() * reciprocal, reader.ReadInt16() * reciprocal, reader.ReadInt16() * reciprocal);

        private static Mesh ReadFittedMesh(Matrix4x4[] originalBind)
        {
            using var r = new BinaryReader(new MemoryStream(Convert.FromBase64String(ValleyRainShellMeshData.FittedV4), false));
            if (r.ReadUInt32() != 0x344B4A52) return null; // 'RJK4', authored rig-fitted mesh only.
            int count = r.ReadUInt16();
            if (count < 500 || count > 4800) return null;
            var verts = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            var weights = new BoneWeight[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 v = Point(r, 1f / 16000f), n = Point(r, 1f / 32760f);
                int a = r.ReadByte(), wa = r.ReadUInt16();
                int b = r.ReadByte(), wb = r.ReadUInt16();
                int c = r.ReadByte(), wc = r.ReadUInt16();
                if (!(Mathf.Abs(v.x) <= .45f && v.y is > .935f and < 1.565f && v.z is > -.160f and < .2f)
                    || !(n.sqrMagnitude is > .99f and < 1.01f) || wa <= 0 || wa + wb + wc != 65535
                    || wa < wb || wb < wc || a >= BoneNames.Length || b >= BoneNames.Length || c >= BoneNames.Length)
                    return null;
                verts[i] = v;
                normals[i] = n;
                uv[i] = new(v.x * 3f + .5f, (v.y - .94f) * 2f);
                weights[i] = new BoneWeight {
                    boneIndex0 = a, boneIndex1 = b, boneIndex2 = c,
                    weight0 = wa / 65535f, weight1 = wb / 65535f, weight2 = wc / 65535f
                };
            }
            var surfaces = new int[3][];
            for (int s = 0; s < surfaces.Length; s++)
            {
                int n = r.ReadUInt16();
                if (n < 3 || n > 13500 || n % 3 != 0) return null;
                surfaces[s] = new int[n];
                for (int i = 0; i < n; i++)
                {
                    int id = r.ReadUInt16();
                    if (id >= count) return null;
                    surfaces[s][i] = id;
                }
            }
            if (r.BaseStream.Position != r.BaseStream.Length) return null;
            Mesh m = new() { name = "Fitted storm overjacket", hideFlags = HideFlags.DontSave };
            m.vertices = verts;
            m.normals = normals;
            m.uv = uv;
            m.bindposes = originalBind;
            m.boneWeights = weights;
            m.subMeshCount = 3;
            for (int i = 0; i < surfaces.Length; i++) m.SetTriangles(surfaces[i], i, false);
            m.RecalculateBounds();
            return m;
        }

        private void OnDestroy()
        {
            if (mantle != null) Destroy(mantle);
            if (cloth != null)
                foreach (Material m in cloth)
                    if (m != null) Destroy(m);
        }
    }
}
