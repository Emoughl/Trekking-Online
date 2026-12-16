using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TrekkingOnline.Prototype
{
    public static class ValleyTrailSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/ValleyTrail.unity";
        private const string MovementScenePath = "Assets/Scenes/MovementPrototype.unity";
        private const string AssetRoot = "Assets/Environment/ValleyTrail";
        private const string TerrainDataPath = AssetRoot + "/ValleyTrailTerrain.asset";
        private const string TerrainMaterialPath = AssetRoot + "/ValleyTerrain.mat";
        private const string CreekMeshPath = AssetRoot + "/ValleyCreek.asset";
        private const string PinesMeshPath = AssetRoot + "/ValleyPines.asset";
        private const string RocksMeshPath = AssetRoot + "/ValleyRocks.asset";
        private const string ShelterPrefabPath = "Assets/Environment/TrailheadShelter.prefab";
        private const string LookoutPrefabPath = "Assets/Environment/LookoutPlatform.prefab";
        private const string ValleyShelterPrefabPath = AssetRoot + "/ValleyTrailheadShelter.prefab";
        private const string ValleyLookoutPrefabPath = AssetRoot + "/ValleyLookoutPlatform.prefab";
        private const string HikerGlbPath = "Assets/Art/Models/hiker_trekker.glb";
        private const string ShelterGlbPath = "Assets/Art/Models/trailhead_shelter.glb";
        private const string LookoutGlbPath = "Assets/Art/Models/lookout_platform.glb";
        private const string SignpostGlbPath = "Assets/Art/Models/trail_signpost.glb";
        private const string TimberMaterialPath = "Assets/Environment/Timber.mat";
        private const string GraniteMaterialPath = "Assets/Environment/Granite.mat";
        private const string CourseMaterialGuid = "31321ba15b8f8eb4c954353edc038b1d";

        // Alpine cirque layout (Draft): positions live in ValleyTrailLayout so the runtime reads the same numbers.
        private static readonly Vector3 TerrainOrigin = ValleyTrailLayout.TerrainOrigin;
        private static readonly Vector3 TerrainSize = ValleyTrailLayout.TerrainSize;
        private const int HeightmapResolution = 513;
        private const int AlphamapResolution = 512;
        // Each trail height is the valley profile averaged over this much path, so hairpins share the climb.
        private const float TrailHeightWindow = 25f;
        private const float WaypointSpacing = 4f;
        private const string TarnMeshPath = AssetRoot + "/ValleyTarn.asset";
        private const string TarnMaterialPath = AssetRoot + "/ValleyTarn.mat";
        private static readonly string[] PinePrefabPaths =
        {
            AssetRoot + "/ValleyPine01.prefab", AssetRoot + "/ValleyPine02.prefab", AssetRoot + "/ValleyPine03.prefab"
        };

        // Flat clearings stamped into the heightmap: trailhead, junction, lookout and campsite.
        private readonly struct Pad
        {
            public readonly Vector2 Center;
            public readonly float Y, Inner, Outer;
            public Pad(Vector2 center, float y, float inner, float outer)
            {
                Center = center;
                Y = y;
                Inner = inner;
                Outer = outer;
            }
        }

        private static Pad[] pads = Array.Empty<Pad>();
        private static Rect trailBounds;
        private static readonly Color DirectTrailColor = new(0.68f, 0.44f, 0.22f);
        private static readonly Color GentleTrailColor = new(0.22f, 0.53f, 0.68f);
        private static readonly Color ArrowWhiteColor = new(0.99f, 0.96f, 0.85f);
        private static readonly Color LookoutGoldColor = new(0.97f, 0.75f, 0.19f);

        [MenuItem("Trekking Online/Rebuild Valley Trail Scene")]
        public static void BuildScene()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Environment/ValleyTrail"));
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));

            Vector2 trailhead2 = ValleyTrailLayout.Trailhead;
            Vector2 junction2 = ValleyTrailLayout.Junction;
            Vector2 lookout2 = ValleyTrailLayout.Lookout;
            Vector2 camp2 = ValleyTrailLayout.CampSite;

            Vector3[] denseDirect = BuildTrail(ValleyTrailLayout.DirectControls);
            Vector3[] denseGentle = BuildTrail(ValleyTrailLayout.GentleControls);
            Vector3[] directPoints = TrailWaypoints(denseDirect, junction2);
            Vector3[] gentlePoints = TrailWaypoints(denseGentle, junction2);

            pads = new[]
            {
                new Pad(trailhead2, denseDirect[0].y, 7.5f, 12f),
                new Pad(junction2, .5f * (directPoints[1].y + gentlePoints[1].y), 3.2f, 6f),
                new Pad(lookout2, .5f * (denseDirect[^1].y + denseGentle[^1].y), 5.5f, 9.2f),
                new Pad(camp2, ValleyTrailLayout.ValleyProfile(camp2.y), 4.2f, 8f)
            };
            trailBounds = TrailBounds(denseDirect, denseGentle, 16f);

            TerrainLayer[] layers = CreateTerrainLayers();
            TerrainData terrainData = CreateOrUpdateTerrainData(layers, denseDirect, denseGentle);
            Material terrainMaterial = CreateTerrainMaterial();

            Material directSignMat = CreateLitMaterial(AssetRoot + "/DirectSign.mat", DirectTrailColor, 0.2f);
            Material gentleSignMat = CreateLitMaterial(AssetRoot + "/GentleSign.mat", GentleTrailColor, 0.2f);
            Material arrowMat = CreateLitMaterial(AssetRoot + "/SignArrow.mat", ArrowWhiteColor, 0.15f);
            Material trailheadMat = CreateLitMaterial(AssetRoot + "/TrailheadMarker.mat", ArrowWhiteColor, 0.15f);
            Material lookoutMat = CreateLitMaterial(AssetRoot + "/LookoutMarker.mat", LookoutGoldColor, 0.25f);
            Material creekMat = AssetDatabase.LoadAssetAtPath<Material>(AssetRoot + "/ValleyCreek.mat");
            Material tarnMat = CreateTarnMaterial(creekMat);
            Material pineTrunkMat = CreateLitMaterial(AssetRoot + "/PineTrunk.mat", new Color(0.27f, 0.19f, 0.13f), 0.1f);
            Material pineFoliageA = CreateLitMaterial(AssetRoot + "/PineFoliageDark.mat", new Color(0.13f, 0.27f, 0.19f), 0.12f);
            Material pineFoliageB = CreateLitMaterial(AssetRoot + "/PineFoliageMid.mat", new Color(0.18f, 0.34f, 0.22f), 0.12f);
            Material pineFoliageC = CreateLitMaterial(AssetRoot + "/PineFoliageLight.mat", new Color(0.23f, 0.39f, 0.24f), 0.12f);

            Material timberMat = AssetDatabase.LoadAssetAtPath<Material>(TimberMaterialPath);
            Material graniteMat = AssetDatabase.LoadAssetAtPath<Material>(GraniteMaterialPath);
            Material hikerMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                AssetDatabase.GUIDToAssetPath(CourseMaterialGuid));

            ReimportGlbIfNeeded(HikerGlbPath);
            ReimportGlbIfNeeded(ShelterGlbPath);
            ReimportGlbIfNeeded(LookoutGlbPath);
            ReimportGlbIfNeeded(SignpostGlbPath);

            GameObject hikerGlb = AssetDatabase.LoadAssetAtPath<GameObject>(HikerGlbPath);
            GameObject signpostGlb = AssetDatabase.LoadAssetAtPath<GameObject>(SignpostGlbPath);
            string activeShelterPrefab = EnsureGlbLandmarkPrefab(
                ShelterGlbPath, ValleyShelterPrefabPath, ShelterPrefabPath, "ValleyTrailheadShelter", isShelter: true);
            string activeLookoutPrefab = EnsureGlbLandmarkPrefab(
                LookoutGlbPath, ValleyLookoutPrefabPath, LookoutPrefabPath, "ValleyLookoutPlatform", isShelter: false);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.68f, 0.76f, 0.78f);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 620f;

            var root = new GameObject("Valley Trail");
            ValleyTrailCourse course = root.AddComponent<ValleyTrailCourse>();

            var terrainObject = new GameObject("Valley Terrain");
            terrainObject.transform.SetParent(root.transform, false);
            terrainObject.transform.position = TerrainOrigin;
            Terrain terrain = terrainObject.AddComponent<Terrain>();
            terrain.terrainData = terrainData;
            terrain.materialTemplate = terrainMaterial;
            terrain.heightmapPixelError = 5f;
            terrain.basemapDistance = 160f;
            terrain.treeDistance = 420f;
            terrain.drawInstanced = false;
            TerrainCollider terrainCollider = terrainObject.AddComponent<TerrainCollider>();
            terrainCollider.terrainData = terrainData;

            float SampleY(float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + TerrainOrigin.y;
            Vector3 OnGround(Vector3 p) => new(p.x, SampleY(p.x, p.z), p.z);
            Vector3 Ground2(Vector2 p) => OnGround(new Vector3(p.x, 0f, p.y));

            LogTrailSlopeMetrics("Direct (Brown)", denseDirect, SampleY);
            LogTrailSlopeMetrics("Gentle (Blue)", denseGentle, SampleY);

            // Directional sun light
            var sunObject = new GameObject("Sun");
            sunObject.transform.SetParent(root.transform, false);
            sunObject.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.color = new Color(1.0f, 0.96f, 0.89f);
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;

            // Landmarks: the shelter keeps its offset from the trailhead; the platform rail faces the tarn.
            var landmarksRoot = new GameObject("Landmarks");
            landmarksRoot.transform.SetParent(root.transform, false);
            PlacePrefab(activeShelterPrefab, "Trailhead Shelter", landmarksRoot.transform,
                Ground2(trailhead2 + new Vector2(-5.2f, -1.8f)), Quaternion.Euler(0f, 18f, 0f));
            Vector2 toTarn = (ValleyTrailLayout.TarnCenter - lookout2).normalized;
            float lookoutYaw = Mathf.Atan2(toTarn.x, toTarn.y) * Mathf.Rad2Deg;
            PlacePrefab(activeLookoutPrefab, "Lookout Platform", landmarksRoot.transform,
                Ground2(lookout2 + toTarn * 3.2f), Quaternion.Euler(0f, lookoutYaw, 0f));

            // Trailhead and lookout ground markers
            var markersRoot = new GameObject("Markers");
            markersRoot.SetActive(false); // Prototype pads remain available for debugging.
            markersRoot.transform.SetParent(root.transform, false);
            Vector3 trailheadPos = Ground2(trailhead2);
            Vector3 junctionPos = Ground2(junction2);
            Vector3 lookoutPos = Ground2(lookout2);
            CreateGroundMarker("White Trailhead Marker", markersRoot.transform, trailheadPos, 3.0f, trailheadMat);
            CreateGroundMarker("Golden Lookout Marker", markersRoot.transform, lookoutPos, 3.0f, lookoutMat);

            // Editable waypoint transforms that drive route & field map at runtime. Index 0 is the trailhead,
            // 1 the junction, the last one the lookout; the rest follow the built trail every few metres.
            var waypointsRoot = new GameObject("Waypoints");
            waypointsRoot.transform.SetParent(root.transform, false);
            Transform trailheadT = CreateWaypoint("TrailheadPoint", waypointsRoot.transform, trailheadPos);
            Transform junctionT = CreateWaypoint("JunctionPoint", waypointsRoot.transform, junctionPos);
            Transform lookoutT = CreateWaypoint("LookoutPoint", waypointsRoot.transform, lookoutPos);

            var directGroup = new GameObject("Direct Waypoints");
            directGroup.transform.SetParent(waypointsRoot.transform, false);
            var directTransforms = new Transform[directPoints.Length];
            for (int i = 0; i < directPoints.Length; i++)
            {
                directTransforms[i] = CreateWaypoint($"Direct_{i:000}", directGroup.transform, OnGround(directPoints[i]));
            }

            var gentleGroup = new GameObject("Gentle Waypoints");
            gentleGroup.transform.SetParent(waypointsRoot.transform, false);
            var gentleTransforms = new Transform[gentlePoints.Length];
            for (int i = 0; i < gentlePoints.Length; i++)
            {
                gentleTransforms[i] = CreateWaypoint($"Gentle_{i:000}", gentleGroup.transform, OnGround(gentlePoints[i]));
            }

            // 3D directional signposts at the fork, along both routes, and at the lookout for the return.
            var signpostsRoot = new GameObject("Signposts");
            signpostsRoot.transform.SetParent(root.transform, false);
            Vector2[] direct2 = ValleyTrailLayout.DirectControls;
            Vector2[] gentle2 = ValleyTrailLayout.GentleControls;
            Vector3 Toward(Vector2 target, Vector3 from) => new(target.x - from.x, 0f, target.y - from.z);

            // In the wedge between the two branches, facing hikers who arrive from the trailhead.
            Vector3 junctionSignPos = Ground2(junction2 + new Vector2(1.2f, 6.5f));
            CreateSignpost("Junction Signpost", signpostsRoot.transform, junctionSignPos, timberMat, signpostGlb, new[]
            {
                new SignBoardSpec("Direct Steep Sign", 1.82f, Toward(direct2[2], junctionSignPos), directSignMat, arrowMat),
                new SignBoardSpec("Gentle Long Sign", 1.18f, Toward(gentle2[2], junctionSignPos), gentleSignMat, arrowMat)
            });

            Vector3 directMidSignPos = OnGround(Beside(denseDirect, direct2[5], -3.4f));
            CreateSignpost("Direct Ridge Signpost", signpostsRoot.transform, directMidSignPos, timberMat, signpostGlb, new[]
            {
                new SignBoardSpec("Direct Lookout Sign", 1.72f, Toward(direct2[6], directMidSignPos), directSignMat, arrowMat)
            });

            Vector3 gentleCreekSignPos = OnGround(Beside(denseGentle, gentle2[6], 3.4f));
            CreateSignpost("Gentle Creek Signpost", signpostsRoot.transform, gentleCreekSignPos, timberMat, signpostGlb, new[]
            {
                new SignBoardSpec("Gentle Traverse Sign", 1.72f, Toward(gentle2[7], gentleCreekSignPos), gentleSignMat, arrowMat)
            });

            Vector3 gentleShoulderSignPos = OnGround(Beside(denseGentle, gentle2[^5], -3.4f));
            CreateSignpost("Gentle Shoulder Signpost", signpostsRoot.transform, gentleShoulderSignPos, timberMat, signpostGlb, new[]
            {
                new SignBoardSpec("Gentle Lookout Sign", 1.72f, Toward(gentle2[^4], gentleShoulderSignPos), gentleSignMat, arrowMat)
            });

            Vector3 lookoutReturnSignPos = Ground2(lookout2 + new Vector2(-3.5f, -3.4f));
            CreateSignpost("Lookout Return Signpost", signpostsRoot.transform, lookoutReturnSignPos, timberMat, signpostGlb, new[]
            {
                new SignBoardSpec("Return Direct Sign", 1.82f, Toward(direct2[^2], lookoutReturnSignPos), directSignMat, arrowMat),
                new SignBoardSpec("Return Gentle Sign", 1.18f, Toward(gentle2[^2], lookoutReturnSignPos), gentleSignMat, arrowMat)
            });
            foreach (Transform sign in signpostsRoot.transform)
            {
                Vector3 p = sign.position;
                ClosestPointOnPolyline(p.x, p.z, denseDirect, out float dd, out _, out _);
                ClosestPointOnPolyline(p.x, p.z, denseGentle, out float gd, out _, out _);
                Debug.Log($"[ValleyTrailSceneBuilder] {sign.name}: {Mathf.Min(dd, gd):F1} m from the nearest trail centre");
            }

            // Scenery: creek ribbon, tarn surface, pines, boulders and cairns.
            var sceneryRoot = new GameObject("Valley Scenery");
            sceneryRoot.transform.SetParent(root.transform, false);

            Mesh creekMesh = SaveMeshAsset(CreateCreekMesh(), CreekMeshPath);
            CreateMeshObject("Mountain Creek", sceneryRoot.transform, creekMesh, new[] { creekMat }, castShadows: false);
            Mesh tarnMesh = SaveMeshAsset(CreateTarnMesh(), TarnMeshPath);
            CreateMeshObject("Cirque Tarn", sceneryRoot.transform, tarnMesh, new[] { tarnMat }, castShadows: false);

            if (!PaintPines(terrainData, denseDirect, denseGentle))
            {
                Mesh pinesMesh = SaveMeshAsset(CreatePinesMesh(SampleY, denseDirect, denseGentle), PinesMeshPath);
                CreateMeshObject("Valley Pines", sceneryRoot.transform, pinesMesh,
                    new[] { pineTrunkMat, pineFoliageA, pineFoliageB, pineFoliageC }, castShadows: false);
            }

            CreateBoulders(sceneryRoot.transform, terrainData, SampleY, denseDirect, denseGentle,
                graniteMat != null ? graniteMat : timberMat);

            GameObject cairn = LoadSceneryModel("trail_cairn");
            if (cairn != null)
            {
                PlaceScenery(cairn, sceneryRoot.transform, Ground2(junction2 + new Vector2(-2.8f, -1f)), 0f);
                PlaceScenery(cairn, sceneryRoot.transform, OnGround(Beside(denseDirect, direct2[9], 3.6f)), 135f);
            }

            // Wire serialized fields on ValleyTrailCourse
            SerializedObject serializedCourse = new(course);
            serializedCourse.FindProperty("valleyTerrain").objectReferenceValue = terrain;
            serializedCourse.FindProperty("hikerMaterial").objectReferenceValue = hikerMaterial;
            serializedCourse.FindProperty("customHikerModelPrefab").objectReferenceValue = hikerGlb;
            serializedCourse.FindProperty("trailLabel").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/trail_label_vi.glb");
            serializedCourse.FindProperty("expeditionPack").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/expedition_pack.glb");
            serializedCourse.FindProperty("alpineSky").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Highlands/AlpineSky.mat");
            serializedCourse.FindProperty("meadowMaterial").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Highlands/Meadow.mat");
            serializedCourse.FindProperty("creekBankMaterial").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Highlands/CreekBank.mat");
            serializedCourse.FindProperty("campMaterial").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Highlands/CampProp.mat");
            serializedCourse.FindProperty("timberMaterial").objectReferenceValue = timberMat;
            serializedCourse.FindProperty("trailheadPoint").objectReferenceValue = trailheadT;
            serializedCourse.FindProperty("junctionPoint").objectReferenceValue = junctionT;
            serializedCourse.FindProperty("lookoutPoint").objectReferenceValue = lookoutT;
            SetTransformArray(serializedCourse.FindProperty("directWaypoints"), directTransforms);
            SetTransformArray(serializedCourse.FindProperty("gentleWaypoints"), gentleTransforms);
            serializedCourse.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            UpdateBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[ValleyTrailSceneBuilder] Built {ScenePath} successfully.");
        }

        // Dense spline samples (0.75 m) along the control points. Heights follow the valley profile,
        // averaged over TrailHeightWindow metres of path so switchback turns do not carry the whole climb.
        private static Vector3[] BuildTrail(Vector2[] controls)
        {
            var controls3 = new Vector3[controls.Length];
            for (int i = 0; i < controls.Length; i++) controls3[i] = new Vector3(controls[i].x, 0f, controls[i].y);
            Vector3[] dense = SamplePolyline(controls3, 0.75f);
            var along = new float[dense.Length];
            var floor = new float[dense.Length];
            for (int i = 0; i < dense.Length; i++)
            {
                if (i > 0) along[i] = along[i - 1] + Vector2.Distance(new Vector2(dense[i - 1].x, dense[i - 1].z), new Vector2(dense[i].x, dense[i].z));
                floor[i] = ValleyTrailLayout.ValleyProfile(dense[i].z);
            }
            int lo = 0, hi = 0;
            float sum = 0f;
            for (int i = 0; i < dense.Length; i++)
            {
                while (hi < dense.Length && along[hi] - along[i] <= TrailHeightWindow) sum += floor[hi++];
                while (along[i] - along[lo] > TrailHeightWindow) sum -= floor[lo++];
                dense[i].y = sum / (hi - lo);
            }
            return dense;
        }

        // Runtime waypoints: trailhead, the exact junction, then one point every WaypointSpacing metres, then the lookout.
        private static Vector3[] TrailWaypoints(Vector3[] dense, Vector2 junction)
        {
            int junctionIndex = 0;
            float best = float.PositiveInfinity;
            for (int i = 0; i < dense.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(dense[i].x, dense[i].z), junction);
                if (d < best)
                {
                    best = d;
                    junctionIndex = i;
                }
            }
            var points = new List<Vector3> { dense[0], new(junction.x, dense[junctionIndex].y, junction.y) };
            float walked = 0f;
            for (int i = junctionIndex + 1; i < dense.Length - 1; i++)
            {
                walked += Vector3.Distance(dense[i - 1], dense[i]);
                if (walked < WaypointSpacing) continue;
                if (Vector3.Distance(dense[i], dense[^1]) < WaypointSpacing * .5f) break;
                points.Add(dense[i]);
                walked = 0f;
            }
            points.Add(dense[^1]);
            return points.ToArray();
        }

        // A point beside the trail, offset to the right of the walking direction (negative: to the left).
        private static Vector3 Beside(Vector3[] dense, Vector2 near, float offset)
        {
            int index = 0;
            float best = float.PositiveInfinity;
            for (int i = 0; i < dense.Length; i++)
            {
                float d = Vector2.Distance(new Vector2(dense[i].x, dense[i].z), near);
                if (d < best)
                {
                    best = d;
                    index = i;
                }
            }
            Vector3 tangent = dense[Mathf.Min(dense.Length - 1, index + 2)] - dense[Mathf.Max(0, index - 2)];
            Vector2 right = new Vector2(tangent.z, -tangent.x).normalized;
            return new Vector3(dense[index].x + right.x * offset, 0f, dense[index].z + right.y * offset);
        }

        private static Rect TrailBounds(Vector3[] a, Vector3[] b, float margin)
        {
            float minX = float.PositiveInfinity, minZ = float.PositiveInfinity;
            float maxX = float.NegativeInfinity, maxZ = float.NegativeInfinity;
            foreach (Vector3[] trail in new[] { a, b })
            {
                foreach (Vector3 p in trail)
                {
                    minX = Mathf.Min(minX, p.x);
                    maxX = Mathf.Max(maxX, p.x);
                    minZ = Mathf.Min(minZ, p.z);
                    maxZ = Mathf.Max(maxZ, p.z);
                }
            }
            return Rect.MinMaxRect(minX - margin, minZ - margin, maxX + margin, maxZ + margin);
        }

        // Distance to a trail, skipping the search far from both trails. The bench height is a Gaussian-weighted
        // blend over every nearby segment (weighted by segment length), not the single closest one: at a switchback
        // the two legs sit a few metres apart at different heights, and a nearest-leg height leaves a step between them.
        private const float TrailBlendSigma = 2.4f;

        private static float TrailDistance(float x, float z, Vector3[] samples, out float height)
        {
            height = 0f;
            if (!trailBounds.Contains(new Vector2(x, z))) return float.PositiveInfinity;
            Vector2 p = new(x, z);
            float bestSqr = float.PositiveInfinity, bestHeight = 0f, kSum = 0f, hSum = 0f;
            const float reachSqr = 4f * TrailBlendSigma * 4f * TrailBlendSigma;
            for (int i = 1; i < samples.Length; i++)
            {
                Vector3 a3 = samples[i - 1], b3 = samples[i];
                Vector2 a = new(a3.x, a3.z), ab = new Vector2(b3.x, b3.z) - a;
                float lenSqr = ab.sqrMagnitude;
                float t = lenSqr > 0.00001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSqr) : 0f;
                float dSqr = (p - (a + ab * t)).sqrMagnitude;
                float h = Mathf.Lerp(a3.y, b3.y, t);
                if (dSqr < bestSqr)
                {
                    bestSqr = dSqr;
                    bestHeight = h;
                }
                if (dSqr < reachSqr)
                {
                    float k = Mathf.Exp(-dSqr / (2f * TrailBlendSigma * TrailBlendSigma)) * Mathf.Sqrt(lenSqr);
                    kSum += k;
                    hSum += h * k;
                }
            }
            height = kSum > 1e-6f ? hSum / kSum : bestHeight;
            return Mathf.Sqrt(bestSqr);
        }

        // Layer order matters: 0-3 keep their old meaning (ValleyMeadow reads layer 0); 4 scree and 5 snow are new.
        // URP Terrain Lit draws four layers per pass, so six layers cost one extra pass.
        private static TerrainLayer[] CreateTerrainLayers()
        {
            return new[]
            {
                CreateTerrainLayer("ValleyMeadow", "leafy_grass", new Color(0.28f, 0.43f, 0.25f), new Color(0.23f, 0.37f, 0.21f), 3.3f, 101),
                CreateTerrainLayer("ValleyRock", "marble_cliff_02", new Color(0.46f, 0.47f, 0.45f), new Color(0.36f, 0.37f, 0.36f), 6.8f, 202),
                CreateTerrainLayer("DirectTrailDirt", "rocky_trail_02", new Color(0.58f, 0.42f, 0.25f), new Color(0.49f, 0.35f, 0.20f), 2.6f, 303),
                CreateTerrainLayer("GentleTrailGravel", "rocky_trail", new Color(0.34f, 0.50f, 0.58f), new Color(0.28f, 0.43f, 0.51f), 2.5f, 404),
                CreateTerrainLayer("AlpineScree", "alpine_scree", new Color(0.48f, 0.46f, 0.42f), new Color(0.38f, 0.36f, 0.33f), 4.2f, 505),
                CreateTerrainLayer("AlpineSnow", "alpine_snow", new Color(0.90f, 0.92f, 0.95f), new Color(0.82f, 0.85f, 0.90f), 7.5f, 606)
            };
        }

        private static TerrainLayer CreateTerrainLayer(string name, string source, Color baseColor, Color accentColor, float tileSize, int seed)
        {
            string texPath = $"{AssetRoot}/{name}Albedo.png";
            string path = $"Assets/Art/Highlands/{source}";
            Texture2D texture = LoadTexture(path + "_Diffuse");
            if (texture == null) texture = CreateTileTexture(texPath, baseColor, accentColor, seed);
            Texture2D normal = LoadTexture(path + "_nor_gl", normalMap: true);

            string layerPath = $"{AssetRoot}/{name}.terrainlayer";
            TerrainLayer layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, layerPath);
            }
            layer.diffuseRemapMax = name switch
            {
                "ValleyMeadow" => new Vector4(.48f, .83f, .54f, 1f),
                "ValleyRock" => new Vector4(.43f, .56f, .67f, 1f),
                _ => Vector4.one
            };
            layer.diffuseTexture = texture;
            layer.normalMapTexture = normal;
            layer.tileSize = new Vector2(tileSize, tileSize);
            layer.tileOffset = Vector2.zero;
            layer.metallic = 0f;
            layer.smoothness = name == "AlpineSnow" ? 0.22f : 0.08f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        // Accepts the Poly Haven .jpg files and the project's generated .png files.
        private static Texture2D LoadTexture(string pathWithoutExtension, bool normalMap = false)
        {
            foreach (string extension in new[] { ".jpg", ".png" })
            {
                string path = pathWithoutExtension + extension;
                if (!File.Exists(path)) continue;
                // Only the generated .png files are adjusted; the imported Poly Haven files keep their settings.
                if (extension == ".png" && AssetImporter.GetAtPath(path) is TextureImporter importer)
                {
                    bool dirty = importer.wrapMode != TextureWrapMode.Repeat;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    if (normalMap && importer.textureType != TextureImporterType.NormalMap)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        dirty = true;
                    }
                    if (importer.maxTextureSize > 1024)
                    {
                        importer.maxTextureSize = 1024;
                        dirty = true;
                    }
                    if (dirty) importer.SaveAndReimport();
                }
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            return null;
        }

        private static Material CreateTarnMaterial(Material creek)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(TarnMaterialPath);
            if (mat == null && creek != null)
            {
                mat = new Material(creek);
                AssetDatabase.CreateAsset(mat, TarnMaterialPath);
            }
            if (mat == null) return null;
            if (creek != null) mat.shader = creek.shader;
            // Still glacial water: barely moving ripples, turquoise shallows over pale silt, deep teal centre.
            mat.SetFloat("_Lake", 1f);
            mat.SetFloat("_Speed", .05f);
            mat.SetColor("_Shallow", new Color(.17f, .58f, .55f));
            mat.SetColor("_Deep", new Color(.03f, .29f, .33f));
            EditorUtility.SetDirty(mat);
            return mat;
        }
        private static Texture2D CreateTileTexture(string assetPath, Color a, Color b, int seed)
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var rng = new System.Random(seed);
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float wave = 0.5f + 0.25f * Mathf.Sin(x * Mathf.PI * 2f / size) * Mathf.Cos(y * Mathf.PI * 2f / size);
                    float grain = ((float)rng.NextDouble() - 0.5f) * 0.28f;
                    float t = Mathf.Clamp01(wave + grain);
                    pixels[y * size + x] = Color.Lerp(a, b, t);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();

            string diskPath = Path.Combine(Application.dataPath, assetPath["Assets/".Length..]);
            File.WriteAllBytes(diskPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.sRGBTexture = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static TerrainData CreateOrUpdateTerrainData(TerrainLayer[] layers, Vector3[] directSamples, Vector3[] gentleSamples)
        {
            TerrainData data = AssetDatabase.LoadAssetAtPath<TerrainData>(TerrainDataPath);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, TerrainDataPath);
            }

            data.heightmapResolution = HeightmapResolution;
            data.alphamapResolution = AlphamapResolution;
            data.baseMapResolution = 512;
            data.size = TerrainSize;
            data.terrainLayers = layers;

            // 1. Raw landform (valley, walls, cirque, peaks, ridged noise). 2. Thermal erosion on the mountains only.
            // 3. Carve the creek and tarn, then stamp clearings and trail benches.
            int n = HeightmapResolution;
            var raw = new float[n, n];
            var rugged = new float[n, n];
            for (int hz = 0; hz < n; hz++)
            {
                float z = TerrainOrigin.z + (hz / (float)(n - 1)) * TerrainSize.z;
                for (int hx = 0; hx < n; hx++)
                {
                    float x = TerrainOrigin.x + (hx / (float)(n - 1)) * TerrainSize.x;
                    raw[hz, hx] = RawHeight(x, z, out float mountain);
                    rugged[hz, hx] = mountain;
                }
            }
            ThermalErosion(raw, rugged, iterations: 36, talus: .85f, rate: .45f);

            var heights = new float[n, n];
            for (int hz = 0; hz < n; hz++)
            {
                float z = TerrainOrigin.z + (hz / (float)(n - 1)) * TerrainSize.z;
                for (int hx = 0; hx < n; hx++)
                {
                    float x = TerrainOrigin.x + (hx / (float)(n - 1)) * TerrainSize.x;
                    float worldY = FinalHeight(x, z, raw[hz, hx], directSamples, gentleSamples);
                    heights[hz, hx] = Mathf.Clamp01((worldY - TerrainOrigin.y) / TerrainSize.y);
                }
            }
            data.SetHeights(0, 0, heights);

            // Paint alphamaps (0 Meadow, 1 Rock, 2 Direct dirt, 3 Gentle gravel, 4 Scree, 5 Snow).
            Vector2 trailhead = ValleyTrailLayout.Trailhead, lookout = ValleyTrailLayout.Lookout;
            float junctionZ = ValleyTrailLayout.Junction.y;
            var alphas = new float[AlphamapResolution, AlphamapResolution, 6];
            for (int az = 0; az < AlphamapResolution; az++)
            {
                float nz = (az + 0.5f) / AlphamapResolution;
                float z = TerrainOrigin.z + nz * TerrainSize.z;
                for (int ax = 0; ax < AlphamapResolution; ax++)
                {
                    float nx = (ax + 0.5f) / AlphamapResolution;
                    float x = TerrainOrigin.x + nx * TerrainSize.x;

                    float height = data.GetInterpolatedHeight(nx, nz) + TerrainOrigin.y;
                    float steepness = data.GetSteepness(nx, nz);
                    Vector3 normal = data.GetInterpolatedNormal(nx, nz);

                    float directDist = TrailDistance(x, z, directSamples, out _);
                    float gentleDist = TrailDistance(x, z, gentleSamples, out _);
                    float directWeight = 1f - SmoothStep(1.6f, 2.75f, directDist);
                    float gentleWeight = 1f - SmoothStep(1.75f, 3.0f, gentleDist);

                    // Keep the shared trailhead-to-junction approach in warm dirt so the blue trail visibly starts at the fork.
                    if (z < junctionZ + 0.5f)
                    {
                        gentleWeight *= SmoothStep(junctionZ - 1f, junctionZ + 2.5f, z);
                    }

                    // Keep trailhead and lookout clearings earthy dirt.
                    float trailheadPad = 1f - SmoothStep(4.5f, 7.2f, Vector2.Distance(new Vector2(x, z), trailhead));
                    float lookoutPad = 1f - SmoothStep(4.2f, 6.8f, Vector2.Distance(new Vector2(x, z), lookout));
                    directWeight = Mathf.Max(directWeight, Mathf.Max(trailheadPad, lookoutPad));
                    gentleWeight *= 1f - lookoutPad;
                    float trailTotal = Mathf.Clamp01(directWeight + gentleWeight);
                    float open = 1f - trailTotal;

                    // Streaks run down the fall line: noise sampled across the slope direction and stretched with height.
                    Vector2 fall = new(normal.x, normal.z);
                    Vector2 across = fall.sqrMagnitude > 1e-4f ? new Vector2(-fall.y, fall.x).normalized : Vector2.right;
                    float streak = Mathf.PerlinNoise((x * across.x + z * across.y) * .21f + 13.7f, height * .018f + 4.1f);
                    float patch = Mathf.PerlinNoise(x * .031f + 71.3f, z * .031f + 12.9f);

                    float rock = Mathf.Max(SmoothStep(31f, 42f, steepness), SmoothStep(100f, 132f, height) * .7f);
                    rock = Mathf.Clamp01(rock * Mathf.Lerp(.7f, 1.25f, streak));
                    float snowLine = height + 22f * (streak - .5f) + 10f * (patch - .5f);
                    float snow = SmoothStep(112f, 140f, snowLine) * (1f - SmoothStep(40f, 56f, steepness));
                    snow = Mathf.Max(snow, SmoothStep(126f, 160f, height) * SmoothStep(.55f, .78f, streak) * .85f);

                    float scree = SmoothStep(19f, 30f, steepness) * SmoothStep(58f, 82f, height) * Mathf.Lerp(.55f, 1f, patch);
                    float tarnR = ValleyTrailLayout.TarnRadius01(x, z);
                    float shore = tarnR < 1.25f ? 1f - SmoothStep(1.08f, 1.25f, tarnR) : 0f;
                    float creekBank = ValleyTrailLayout.HasCreek(z)
                        ? 1f - SmoothStep(2.5f, 5.2f, Mathf.Abs(x - ValleyTrailLayout.CreekCenterX(z)))
                        : 0f;
                    scree = Mathf.Max(scree, Mathf.Max(shore, creekBank * .85f));

                    float snowWeight = snow * open;
                    float rockWeight = rock * (1f - snow) * open;
                    float screeWeight = scree * (1f - rock) * (1f - snow) * open;
                    float meadowWeight = Mathf.Clamp01(open - snowWeight - rockWeight - screeWeight);
                    // Alpine turf thins out above the grass line into rock and scree.
                    float bare = meadowWeight * SmoothStep(ValleyTrailLayout.GrassMaxY, ValleyTrailLayout.GrassMaxY + 26f, height + 12f * (patch - .5f));
                    meadowWeight -= bare;
                    rockWeight += bare * .55f;
                    screeWeight += bare * .45f;

                    float sum = meadowWeight + rockWeight + directWeight + gentleWeight + screeWeight + snowWeight;
                    if (sum < 0.0001f)
                    {
                        meadowWeight = 1f;
                        sum = 1f;
                    }

                    alphas[az, ax, 0] = meadowWeight / sum;
                    alphas[az, ax, 1] = rockWeight / sum;
                    alphas[az, ax, 2] = directWeight / sum;
                    alphas[az, ax, 3] = gentleWeight / sum;
                    alphas[az, ax, 4] = screeWeight / sum;
                    alphas[az, ax, 5] = snowWeight / sum;
                }
            }
            ValleyTrailRockStripAuthoring.ApplyGenerated(data, alphas);
            data.SetAlphamaps(0, 0, alphas);
            EditorUtility.SetDirty(data);
            return data;
        }

        // Valley floor plus original mountains: U-shaped walls, a horseshoe cirque headwall open to the south,
        // a few named-for-later peaks outside the walkable area, and ridged noise only where the ground rises.
        private static float RawHeight(float x, float z, out float mountain)
        {
            float floor = ValleyTrailLayout.ValleyProfile(z);

            // Walls rise with a concave foot (talus apron) and steepen higher up; gullies run down the fall line.
            float west = Mathf.Max(0f, -64f - x);
            float east = Mathf.Max(0f, x - 112f);
            float westWall = 102f * Mathf.Pow(Mathf.Clamp01(west / 165f), 1.55f) * Gully(z, west, 3.7f);
            float eastWall = 96f * Mathf.Pow(Mathf.Clamp01(east / 132f), 1.5f) * Gully(z, east, 8.9f);
            float south = 18f * SmoothStep(0f, 26f, Mathf.Max(0f, -230f - z));

            Vector2 c = ValleyTrailLayout.TarnCenter;
            float r = Vector2.Distance(new Vector2(x, z), c);
            float north = r > 1f ? (z - c.y) / r : 0f;
            float angle = Mathf.Atan2(z - c.y, x - c.x);
            float rim = Mathf.Max(0f, r - 78f);
            float headwall = 108f * Mathf.Pow(Mathf.Clamp01(rim / 120f), 1.45f) * Gully(angle * 110f, rim, 5.3f)
                * SmoothStep(-.45f, .2f, north);

            float peaks =
                Ridge(x, z, -165f, 185f, 55f, 50f, 52f) +   // north-west summit (scenery only)
                Ridge(x, z, 175f, 215f, 60f, 45f, 40f) +
                Ridge(x, z, 40f, 252f, 90f, 30f, 26f) +
                Ridge(x, z, -215f, -30f, 45f, 70f, 30f) +
                Ridge(x, z, 215f, -95f, 40f, 60f, 32f) +
                Ridge(x, z, -150f, -238f, 52f, 28f, 22f) +
                Ridge(x, z, 150f, -242f, 56f, 28f, 22f);

            // Walls and cirque overlap at the corners: take the larger, plus a share of the smaller, so they merge.
            float massif = Mathf.Max(Mathf.Max(westWall, eastWall), headwall);
            float relief = massif + .35f * (westWall + eastWall + headwall - massif) + south + peaks;
            mountain = Mathf.Clamp01(relief / 30f);
            float ridged = RidgedNoise(x, z);
            float hummocks = (Mathf.PerlinNoise(x * .021f + 17.3f, z * .021f + 29.1f) - .5f) * 5.5f
                + (Mathf.PerlinNoise(x * .07f + 51.7f, z * .07f + 13.9f) - .5f) * 1.4f;
            float y = floor + relief * (.7f + .45f * ridged) + 16f * mountain * (ridged - .45f) + hummocks * (1f - .7f * mountain);

            // Soft ceiling: crests approach ~190 m instead of being cut flat at the terrain height.
            const float knee = 158f;
            if (y > knee) y = knee + 36f * (1f - Mathf.Exp(-(y - knee) / 36f));
            return y;
        }

        // Spurs and gullies on a wall: ridged noise that changes fast along the wall and slowly up it.
        private static float Gully(float along, float up, float seed)
        {
            float g = 1f - Mathf.Abs(Mathf.PerlinNoise(along * .045f + seed, up * .012f + seed * 1.7f) * 2f - 1f);
            float fine = 1f - Mathf.Abs(Mathf.PerlinNoise(along * .11f + seed * 2.3f, up * .03f + seed) * 2f - 1f);
            return .72f + .34f * g + .12f * fine;
        }

        // Domain-warped ridged multifractal: sharp crests and spurs, valleys left to the profile.
        private static float RidgedNoise(float x, float z)
        {
            float wx = x + 24f * (Mathf.PerlinNoise(x * .007f + 3.1f, z * .007f + 7.7f) - .5f);
            float wz = z + 24f * (Mathf.PerlinNoise(x * .007f + 11.3f, z * .007f + 1.9f) - .5f);
            float sum = 0f, norm = 0f, amplitude = 1f, frequency = .012f, previous = 1f;
            for (int octave = 0; octave < 5; octave++)
            {
                float value = 1f - Mathf.Abs(Mathf.PerlinNoise(wx * frequency + 37.1f * octave, wz * frequency + 91.7f * octave) * 2f - 1f);
                value *= value;
                sum += value * amplitude * previous;
                norm += amplitude;
                previous = Mathf.Clamp01(value * 1.7f);
                amplitude *= .5f;
                frequency *= 2.05f;
            }
            return sum / norm;
        }

        // Moves material from cells steeper than the talus slope to their lower neighbours (1 m grid),
        // weighted by how mountainous a cell is so the valley floor stays as designed.
        private static void ThermalErosion(float[,] h, float[,] weight, int iterations, float talus, float rate)
        {
            int n = h.GetLength(0);
            var delta = new float[n, n];
            int[] ox = { 1, -1, 0, 0 };
            int[] oz = { 0, 0, 1, -1 };
            for (int it = 0; it < iterations; it++)
            {
                Array.Clear(delta, 0, delta.Length);
                for (int z = 1; z < n - 1; z++)
                {
                    for (int x = 1; x < n - 1; x++)
                    {
                        float w = weight[z, x];
                        if (w <= 0.01f) continue;
                        float here = h[z, x];
                        for (int k = 0; k < 4; k++)
                        {
                            float drop = here - h[z + oz[k], x + ox[k]];
                            if (drop <= talus) continue;
                            float moved = rate * .25f * (drop - talus) * w;
                            delta[z, x] -= moved;
                            delta[z + oz[k], x + ox[k]] += moved;
                        }
                    }
                }
                for (int z = 0; z < n; z++)
                {
                    for (int x = 0; x < n; x++) h[z, x] += delta[z, x];
                }
            }
        }

        private static float FinalHeight(float x, float z, float y, Vector3[] directSamples, Vector3[] gentleSamples)
        {
            // Creek gorge from the tarn outlet down the valley.
            if (z >= ValleyTrailLayout.CreekEndZ && z <= ValleyTrailLayout.CreekStartZ + 10f)
            {
                float creekDist = Mathf.Abs(x - ValleyTrailLayout.CreekCenterX(z));
                float creekBlend = 1f - SmoothStep(2.2f, 15.0f, creekDist);
                creekBlend *= creekBlend * (3f - 2f * creekBlend);
                if (creekBlend > 0f) y = Mathf.Lerp(y, ValleyTrailLayout.CreekWaterY(z) - 1.1f, creekBlend);
            }

            // Tarn basin: up to ~8 m deep, a low pebble shore just above the water.
            float r = ValleyTrailLayout.TarnRadius01(x, z);
            if (r < 1.35f)
            {
                float level = ValleyTrailLayout.TarnLevel;
                float target = r < 1f ? level - .7f - 7.5f * (1f - r * r) : level + .3f + 7f * (r - 1f);
                float w = 1f - SmoothStep(1.0f, 1.35f, r);
                y = Mathf.Lerp(y, r < 1f ? target : Mathf.Min(y, target), w);
            }

            // Stamp flat clearings and smooth trail benches.
            float wSum = 0f, ySum = 0f, wMax = 0f;
            foreach (Pad pad in pads)
            {
                AccumulatePad(x, z, pad.Center.x, pad.Center.y, pad.Y, pad.Inner, pad.Outer, ref wSum, ref ySum, ref wMax);
            }

            float dDist = TrailDistance(x, z, directSamples, out float dHeight);
            float wDirect = 1f - SmoothStep(2.1f, 7.6f, dDist);
            if (wDirect > 0f)
            {
                wSum += wDirect;
                ySum += dHeight * wDirect;
                if (wDirect > wMax) wMax = wDirect;
            }

            float gDist = TrailDistance(x, z, gentleSamples, out float gHeight);
            float wGentle = 1f - SmoothStep(2.3f, 8.2f, gDist);
            if (wGentle > 0f)
            {
                wSum += wGentle;
                ySum += gHeight * wGentle;
                if (wGentle > wMax) wMax = wGentle;
            }

            if (wSum > 0.0001f)
            {
                y = Mathf.Lerp(y, ySum / wSum, Mathf.Clamp01(wMax));
            }

            return Mathf.Clamp(y, 0.3f, TerrainSize.y - 0.5f);
        }
        private static void AccumulatePad(
            float x,
            float z,
            float cx,
            float cz,
            float targetY,
            float innerRadius,
            float outerRadius,
            ref float wSum,
            ref float ySum,
            ref float wMax)
        {
            float dist = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
            float w = 1f - SmoothStep(innerRadius, outerRadius, dist);
            if (w > 0f)
            {
                wSum += w;
                ySum += targetY * w;
                if (w > wMax) wMax = w;
            }
        }

        private static Vector3[] SamplePolyline(Vector3[] controls, float stepMeters)
        {
            var result = new List<Vector3>();
            for (int i = 0; i < controls.Length - 1; i++)
            {
                Vector3 p0 = controls[Mathf.Max(0, i - 1)];
                Vector3 p1 = controls[i];
                Vector3 p2 = controls[i + 1];
                Vector3 p3 = controls[Mathf.Min(controls.Length - 1, i + 2)];

                float segmentLength = Vector3.Distance(p1, p2);
                int steps = Mathf.Max(4, Mathf.CeilToInt(segmentLength / stepMeters));
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps;
                    result.Add(CatmullRom(p0, p1, p2, p3, t));
                }
            }
            result.Add(controls[^1]);
            return result.ToArray();
        }

        private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        private static void ClosestPointOnPolyline(
            float x,
            float z,
            Vector3[] points,
            out float distance,
            out float height,
            out int segmentIndex)
        {
            float bestDistSqr = float.PositiveInfinity;
            float bestHeight = 0f;
            int bestIndex = 0;
            Vector2 p = new(x, z);

            for (int i = 1; i < points.Length; i++)
            {
                Vector3 a3 = points[i - 1];
                Vector3 b3 = points[i];
                Vector2 a = new(a3.x, a3.z);
                Vector2 b = new(b3.x, b3.z);
                Vector2 ab = b - a;
                float lenSqr = ab.sqrMagnitude;
                float t = lenSqr > 0.00001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSqr) : 0f;
                Vector2 closest = a + ab * t;
                float distSqr = (p - closest).sqrMagnitude;
                if (distSqr < bestDistSqr)
                {
                    bestDistSqr = distSqr;
                    bestHeight = Mathf.Lerp(a3.y, b3.y, t);
                    bestIndex = i - 1;
                }
            }

            distance = Mathf.Sqrt(bestDistSqr);
            height = bestHeight;
            segmentIndex = bestIndex;
        }

        private static void LogTrailSlopeMetrics(string label, Vector3[] samples, Func<float, float, float> sampleY)
        {
            float totalHoriz = 0f;
            float maxSlope = 0f;
            for (int i = 1; i < samples.Length; i++)
            {
                Vector3 a = samples[i - 1];
                Vector3 b = samples[i];
                float dx = b.x - a.x;
                float dz = b.z - a.z;
                float horiz = Mathf.Sqrt(dx * dx + dz * dz);
                if (horiz < 0.01f) continue;
                totalHoriz += horiz;
                float dy = Mathf.Abs(sampleY(b.x, b.z) - sampleY(a.x, a.z));
                float slopeDeg = Mathf.Atan2(dy, horiz) * Mathf.Rad2Deg;
                if (slopeDeg > maxSlope) maxSlope = slopeDeg;
            }
            Debug.Log($"[ValleyTrailSceneBuilder] {label}: length={totalHoriz:F1}m, maxTerrainSlope={maxSlope:F1} deg");
        }

        private static Material CreateTerrainMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(TerrainMaterialPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("Could not find 'Universal Render Pipeline/Terrain/Lit' shader.");
            }
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, TerrainMaterialPath);
            }
            else
            {
                mat.shader = shader;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateLitMaterial(string assetPath, Color color, float smoothness)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("Could not find 'Universal Render Pipeline/Lit' shader.");
            }
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void PlacePrefab(string prefabPath, string instanceName, Transform parent, Vector3 position, Quaternion rotation)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[ValleyTrailSceneBuilder] Prefab not found at {prefabPath}");
                return;
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = instanceName;
            instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(position, rotation);
        }

        private static void CreateGroundMarker(string name, Transform parent, Vector3 groundPos, float size, Material mat)
        {
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = name;
            marker.transform.SetParent(parent, false);
            marker.transform.position = groundPos + Vector3.up * 0.025f;
            marker.transform.localScale = new Vector3(size, 0.04f, size);
            UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Transform CreateWaypoint(string name, Transform parent, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            return go.transform;
        }

        private readonly struct SignBoardSpec
        {
            public readonly string Name;
            public readonly float Height;
            public readonly Vector3 PointDirection;
            public readonly Material BoardMaterial;
            public readonly Material ArrowMaterial;

            public SignBoardSpec(string name, float height, Vector3 pointDirection, Material boardMat, Material arrowMat)
            {
                Name = name;
                Height = height;
                PointDirection = pointDirection;
                BoardMaterial = boardMat;
                ArrowMaterial = arrowMat;
            }
        }

        private static void ReimportGlbIfNeeded(string glbPath)
        {
            if (!File.Exists(Path.Combine(Application.dataPath, glbPath["Assets/".Length..])))
            {
                return;
            }
            AssetDatabase.ImportAsset(glbPath, ImportAssetOptions.ForceUpdate);
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(glbPath);
            int textureCount = 0;
            int materialCount = 0;
            foreach (UnityEngine.Object obj in subAssets)
            {
                if (obj is Texture2D) textureCount++;
                if (obj is Material mat)
                {
                    materialCount++;
                    Texture baseTex = mat.HasProperty("baseColorTexture") ? mat.GetTexture("baseColorTexture") : mat.mainTexture;
                    Debug.Log($"[ValleyTrailSceneBuilder] GLB {glbPath}: mat='{mat.name}', baseColorTexture={(baseTex != null ? $"{baseTex.name} ({baseTex.width}x{baseTex.height})" : "NULL")}");
                }
            }
            Debug.Log($"[ValleyTrailSceneBuilder] GLB {glbPath}: materials={materialCount}, textures={textureCount}");
        }

        private static string EnsureGlbLandmarkPrefab(
            string glbPath,
            string targetPrefabPath,
            string fallbackPrefabPath,
            string rootName,
            bool isShelter)
        {
            GameObject glb = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (glb == null)
            {
                return fallbackPrefabPath;
            }

            var root = new GameObject(rootName);
            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(glb);
            visual.name = "Model";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;

            var colliders = new GameObject("Colliders");
            colliders.transform.SetParent(root.transform, false);
            if (isShelter)
            {
                // Matches trailhead_shelter.glb (3.56 x 2.63 x 2.71 m, open front +Z).
                AddBoxCollider(colliders.transform, "Deck Floor", new Vector3(0f, 0.11f, 0f), new Vector3(3.40f, 0.22f, 2.50f));
                AddBoxCollider(colliders.transform, "Back Wall", new Vector3(0f, 1.24f, -1.16f), new Vector3(3.30f, 2.15f, 0.22f));
                AddBoxCollider(colliders.transform, "Post Front Left", new Vector3(-1.46f, 1.24f, 1.06f), new Vector3(0.22f, 2.15f, 0.22f));
                AddBoxCollider(colliders.transform, "Post Front Right", new Vector3(1.46f, 1.24f, 1.06f), new Vector3(0.22f, 2.15f, 0.22f));
                AddBoxCollider(colliders.transform, "Post Rear Left", new Vector3(-1.46f, 1.24f, -1.06f), new Vector3(0.22f, 2.15f, 0.22f));
                AddBoxCollider(colliders.transform, "Post Rear Right", new Vector3(1.46f, 1.24f, -1.06f), new Vector3(0.22f, 2.15f, 0.22f));
            }
            else
            {
                // Matches lookout_platform.glb (2.48 x 1.38 x 1.98 m, open entry -Z, viewing rail +Z).
                AddBoxCollider(colliders.transform, "Deck Floor", new Vector3(0f, 0.08f, 0f), new Vector3(2.38f, 0.16f, 1.88f));
                AddBoxCollider(colliders.transform, "Front Viewing Rail", new Vector3(0f, 0.68f, 0.88f), new Vector3(2.38f, 1.05f, 0.18f));
                AddBoxCollider(colliders.transform, "Left Guard Rail", new Vector3(-1.14f, 0.62f, 0.12f), new Vector3(0.16f, 0.92f, 1.44f));
                AddBoxCollider(colliders.transform, "Right Guard Rail", new Vector3(1.14f, 0.62f, 0.12f), new Vector3(0.16f, 0.92f, 1.44f));
            }

            PrefabUtility.SaveAsPrefabAsset(root, targetPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return targetPrefabPath;
        }

        private static void AddBoxCollider(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            BoxCollider box = go.AddComponent<BoxCollider>();
            box.size = size;
        }

        private static void CreateSignpost(
            string name,
            Transform parent,
            Vector3 groundPos,
            Material postMaterial,
            GameObject signpostGlb,
            SignBoardSpec[] boards)
        {
            var postRoot = new GameObject(name);
            postRoot.transform.SetParent(parent, false);
            postRoot.transform.position = groundPos;

            if (signpostGlb != null && boards.Length > 0)
            {
                Vector3 primaryDir = new(boards[0].PointDirection.x, 0f, boards[0].PointDirection.z);
                if (primaryDir.sqrMagnitude < 0.001f)
                {
                    primaryDir = Vector3.forward;
                }
                primaryDir.Normalize();

                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(signpostGlb);
                model.name = "Signpost Model";
                model.transform.SetParent(postRoot.transform, false);
                model.transform.localPosition = Vector3.zero;
                // trail_signpost.glb arrow points along local -X after glTFast import.
                model.transform.localRotation = Quaternion.FromToRotation(Vector3.left, primaryDir);

                AddBoxCollider(postRoot.transform, "Post Collider", Vector3.up * 1.08f, new Vector3(0.20f, 2.15f, 0.20f));

                // Colored trail blaze band right under the GLB arrow so brown vs blue route reads at a glance.
                GameObject blaze = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blaze.name = "Primary Trail Blaze";
                blaze.transform.SetParent(postRoot.transform, false);
                blaze.transform.localPosition = Vector3.up * 1.54f;
                blaze.transform.localScale = new Vector3(0.21f, 0.14f, 0.21f);
                UnityEngine.Object.DestroyImmediate(blaze.GetComponent<Collider>());
                blaze.GetComponent<Renderer>().sharedMaterial = boards[0].BoardMaterial;

                // Secondary directional board for two-way fork / return signposts.
                for (int i = 1; i < boards.Length; i++)
                {
                    CreateDirectionalBoard(postRoot.transform, boards[i]);
                }
                return;
            }

            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            post.name = "Post";
            post.transform.SetParent(postRoot.transform, false);
            post.transform.localPosition = Vector3.up * 1.05f;
            post.transform.localScale = new Vector3(0.16f, 2.2f, 0.16f);
            post.GetComponent<Renderer>().sharedMaterial = postMaterial;

            foreach (SignBoardSpec spec in boards)
            {
                CreateDirectionalBoard(postRoot.transform, spec);
            }
        }

        private static void CreateDirectionalBoard(Transform postRoot, SignBoardSpec spec)
        {
            Vector3 dir = new(spec.PointDirection.x, 0f, spec.PointDirection.z);
            if (dir.sqrMagnitude < 0.001f)
            {
                dir = Vector3.forward;
            }
            dir.Normalize();

            var boardRoot = new GameObject(spec.Name);
            boardRoot.transform.SetParent(postRoot, false);
            boardRoot.transform.localPosition = Vector3.up * spec.Height;
            // Board points along its local +X axis toward dir.
            boardRoot.transform.localRotation = Quaternion.FromToRotation(Vector3.right, dir);

            GameObject plank = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plank.name = "Board";
            plank.transform.SetParent(boardRoot.transform, false);
            plank.transform.localPosition = new Vector3(0.42f, 0f, 0f);
            plank.transform.localScale = new Vector3(0.95f, 0.36f, 0.09f);
            UnityEngine.Object.DestroyImmediate(plank.GetComponent<Collider>());
            plank.GetComponent<Renderer>().sharedMaterial = spec.BoardMaterial;

            // Pointed tip cap rotated 45 deg at the end of the board for clear 3D arrow silhouette.
            GameObject tip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tip.name = "Pointer Tip";
            tip.transform.SetParent(boardRoot.transform, false);
            tip.transform.localPosition = new Vector3(0.89f, 0f, 0f);
            tip.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            tip.transform.localScale = new Vector3(0.255f, 0.255f, 0.088f);
            UnityEngine.Object.DestroyImmediate(tip.GetComponent<Collider>());
            tip.GetComponent<Renderer>().sharedMaterial = spec.BoardMaterial;

            // Crisp white arrows on BOTH faces (+Z and -Z) so the board reads clearly from either side.
            CreateBoardChevron(boardRoot.transform, +0.052f, spec.ArrowMaterial);
            CreateBoardChevron(boardRoot.transform, -0.052f, spec.ArrowMaterial);
        }

        private static void CreateBoardChevron(Transform boardRoot, float zOffset, Material arrowMat)
        {
            CreateArrowPart("Shaft", boardRoot, new Vector3(0.45f, 0f, zOffset),
                new Vector3(0.56f, 0.055f, 0.02f), Quaternion.identity, arrowMat);
            CreateArrowPart("Wing Top", boardRoot, new Vector3(0.68f, 0.065f, zOffset),
                new Vector3(0.20f, 0.055f, 0.02f), Quaternion.Euler(0f, 0f, -38f), arrowMat);
            CreateArrowPart("Wing Bottom", boardRoot, new Vector3(0.68f, -0.065f, zOffset),
                new Vector3(0.20f, 0.055f, 0.02f), Quaternion.Euler(0f, 0f, 38f), arrowMat);
        }

        private static void CreateArrowPart(
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Quaternion localRot,
            Material mat)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = name;
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = localPos;
            piece.transform.localRotation = localRot;
            piece.transform.localScale = localScale;
            UnityEngine.Object.DestroyImmediate(piece.GetComponent<Collider>());
            piece.GetComponent<Renderer>().sharedMaterial = mat;
        }

        // Water ribbon from the tarn outlet to the south edge. UV0 = (offset across the channel, dx/dz of the
        // centre line); the creek shader reads both instead of a hard-coded centre line.
        private static Mesh CreateCreekMesh()
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            const float halfWidth = ValleyTrailLayout.CreekRibbonHalfWidth;
            float start = ValleyTrailLayout.CreekEndZ, end = ValleyTrailLayout.CreekStartZ;
            int segments = Mathf.CeilToInt(end - start);
            for (int i = 0; i <= segments; i++)
            {
                float z = Mathf.Lerp(start, end, i / (float)segments);
                float cx = ValleyTrailLayout.CreekCenterX(z);
                float y = ValleyTrailLayout.CreekWaterY(z);
                float slope = ValleyTrailLayout.CreekSlope(z);
                vertices.Add(new Vector3(cx - halfWidth, y, z));
                vertices.Add(new Vector3(cx + halfWidth, y, z));
                uvs.Add(new Vector2(-halfWidth, slope));
                uvs.Add(new Vector2(halfWidth, slope));
                if (i == 0) continue;
                int a = vertices.Count - 4;
                triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }

            var mesh = new Mesh { name = "ValleyCreek" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Flat water disc over the tarn basin; the terrain shore hides its rim.
        private static Mesh CreateTarnMesh()
        {
            const int rings = 14, sectors = 72;
            const float reach = 1.18f;
            Vector2 c = ValleyTrailLayout.TarnCenter;
            float yaw = ValleyTrailLayout.TarnYawDegrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(yaw), sin = Mathf.Sin(yaw);
            var vertices = new List<Vector3> { new(c.x, ValleyTrailLayout.TarnLevel, c.y) };
            var triangles = new List<int>();
            for (int ring = 1; ring <= rings; ring++)
            {
                float t = reach * ring / rings;
                for (int s = 0; s < sectors; s++)
                {
                    float a = s * Mathf.PI * 2f / sectors;
                    float u = Mathf.Cos(a) * ValleyTrailLayout.TarnRadiusX * t;
                    float v = Mathf.Sin(a) * ValleyTrailLayout.TarnRadiusZ * t;
                    vertices.Add(new Vector3(c.x + u * cos - v * sin, ValleyTrailLayout.TarnLevel, c.y + u * sin + v * cos));
                }
            }
            for (int s = 0; s < sectors; s++)
            {
                triangles.AddRange(new[] { 0, 1 + (s + 1) % sectors, 1 + s });
            }
            for (int ring = 1; ring < rings; ring++)
            {
                int inner = 1 + (ring - 1) * sectors, outer = 1 + ring * sectors;
                for (int s = 0; s < sectors; s++)
                {
                    int s1 = (s + 1) % sectors;
                    triangles.AddRange(new[] { inner + s, inner + s1, outer + s, inner + s1, outer + s1, outer + s });
                }
            }
            var mesh = new Mesh { name = "ValleyTarn" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, new List<Vector2>(new Vector2[vertices.Count]));
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Pine spots below the treeline, in clumps, clear of trails, clearings, creek and tarn.
        private static List<Vector4> PineSpots(Func<float, float, float> sampleY, Func<float, float, float> steepness,
            Vector3[] directSamples, Vector3[] gentleSamples, int wanted)
        {
            var spots = new List<Vector4>();
            var rng = new System.Random(137);
            float Next() => (float)rng.NextDouble();
            Vector2 camp = ValleyTrailLayout.CampSite;
            for (int i = 0; i < wanted * 30 && spots.Count < wanted; i++)
            {
                float x = Mathf.Lerp(-150f, 170f, Next());
                float z = Mathf.Lerp(-252f, 96f, Next());
                float clump = Mathf.PerlinNoise(x * .019f + 5.3f, z * .019f + 9.1f);
                if (Next() > clump * 1.7f - .38f) continue;

                Vector2 p = new(x, z);
                if (Vector2.Distance(p, ValleyTrailLayout.Trailhead) < 13f) continue;
                if (Vector2.Distance(p, ValleyTrailLayout.Junction) < 8f) continue;
                if (Vector2.Distance(p, ValleyTrailLayout.Lookout) < 12f) continue;
                if (Vector2.Distance(p, camp) < 10f) continue;
                if (ValleyTrailLayout.HasCreek(z) && Mathf.Abs(x - ValleyTrailLayout.CreekCenterX(z)) < 6.5f) continue;
                if (ValleyTrailLayout.TarnRadius01(x, z) < 1.4f) continue;
                if (TrailDistance(x, z, directSamples, out _) < 6f || TrailDistance(x, z, gentleSamples, out _) < 6f) continue;

                float y = sampleY(x, z);
                if (y > ValleyTrailLayout.TreelineY - 10f * Next()) continue;
                if (steepness(x, z) > 33f) continue;
                spots.Add(new Vector4(x, y, z, Mathf.Lerp(.8f, 1.25f, Next())));
            }
            return spots;
        }

        // Terrain trees from the LOD pine prefabs (same pipeline as the hand-painted pines it replaces).
        private static bool PaintPines(TerrainData data, Vector3[] directSamples, Vector3[] gentleSamples)
        {
            var prototypes = new List<TreePrototype>();
            foreach (string path in PinePrefabPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null) prototypes.Add(new TreePrototype { prefab = prefab });
            }
            if (prototypes.Count == 0)
            {
                data.SetTreeInstances(Array.Empty<TreeInstance>(), false);
                data.treePrototypes = Array.Empty<TreePrototype>();
                return false;
            }
            data.treePrototypes = prototypes.ToArray();

            float Y(float x, float z) => data.GetInterpolatedHeight((x - TerrainOrigin.x) / TerrainSize.x, (z - TerrainOrigin.z) / TerrainSize.z) + TerrainOrigin.y;
            float Steep(float x, float z) => data.GetSteepness((x - TerrainOrigin.x) / TerrainSize.x, (z - TerrainOrigin.z) / TerrainSize.z);
            List<Vector4> spots = PineSpots(Y, Steep, directSamples, gentleSamples, 520);
            var rng = new System.Random(911);
            var trees = new TreeInstance[spots.Count];
            for (int i = 0; i < spots.Count; i++)
            {
                Vector4 s = spots[i];
                trees[i] = new TreeInstance
                {
                    position = new Vector3((s.x - TerrainOrigin.x) / TerrainSize.x, 0f, (s.z - TerrainOrigin.z) / TerrainSize.z),
                    prototypeIndex = rng.Next(prototypes.Count),
                    widthScale = s.w,
                    heightScale = s.w * Mathf.Lerp(.9f, 1.12f, (float)rng.NextDouble()),
                    rotation = (float)rng.NextDouble() * Mathf.PI * 2f,
                    color = Color.white,
                    lightmapColor = Color.white
                };
            }
            data.SetTreeInstances(trees, true);
            Debug.Log($"[ValleyTrailSceneBuilder] Painted {trees.Length} pines below {ValleyTrailLayout.TreelineY} m.");
            return true;
        }

        // Fallback when the pine prefabs are missing: the old low-poly cones on the same spots.
        private static Mesh CreatePinesMesh(Func<float, float, float> sampleY, Vector3[] directSamples, Vector3[] gentleSamples)
        {
            var vertices = new List<Vector3>();
            var subMeshes = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            var rng = new System.Random(137);
            foreach (Vector4 s in PineSpots(sampleY, (x, z) => 0f, directSamples, gentleSamples, 520))
            {
                float height = Mathf.Lerp(2.8f, 6.2f, (float)rng.NextDouble()) * s.w;
                Vector3 basePos = new(s.x, s.y - 0.15f, s.z);
                AddCone(basePos, height * 0.55f, height * 0.068f, vertices, subMeshes[0]);
                int foliage = 1 + rng.Next(3);
                AddCone(basePos + Vector3.up * (height * 0.24f), height * 0.56f, height * 0.25f, vertices, subMeshes[foliage]);
                AddCone(basePos + Vector3.up * (height * 0.48f), height * 0.52f, height * 0.19f, vertices, subMeshes[foliage]);
            }

            var mesh = new Mesh { name = "ValleyPines", subMeshCount = subMeshes.Length, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            for (int i = 0; i < subMeshes.Length; i++)
            {
                mesh.SetTriangles(subMeshes[i], i, false);
            }
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static GameObject LoadSceneryModel(string name)
        {
            string path = $"Assets/Art/Models/{name}.glb";
            if (!File.Exists(path)) return null;

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model != null && model.GetComponentInChildren<MeshRenderer>() != null) return model;

            Debug.LogWarning($"[ValleyTrailSceneBuilder] Skipping {path}: no renderable mesh.");
            return null;
        }

        private static void PlaceScenery(GameObject prefab, Transform parent, Vector3 position, float yaw)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        }

        private static void CreateBoulders(Transform parent, TerrainData terrainData, Func<float, float, float> sampleY,
            Vector3[] directSamples, Vector3[] gentleSamples, Material material)
        {
            var models = new List<GameObject>();
            for (int i = 1; i <= 3; i++)
            {
                GameObject model = LoadSceneryModel($"boulder_{i:00}");
                if (model != null) models.Add(model);
            }

            Transform group = null;
            Vector2 junction = ValleyTrailLayout.Junction;
            var rng = new System.Random(509);
            float Next() => (float)rng.NextDouble();
            float Steep(float x, float z) => terrainData.GetSteepness((x - TerrainOrigin.x) / TerrainSize.x, (z - TerrainOrigin.z) / TerrainSize.z);

            void PlaceRock(int variant, float x, float z, float yaw, float scale = 1f)
            {
                var prefab = models[variant % models.Count];
                var rock = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                Vector3 normal = terrainData.GetInterpolatedNormal(
                    (x - TerrainOrigin.x) / TerrainSize.x, (z - TerrainOrigin.z) / TerrainSize.z);
                var rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, yaw, 0f);
                rock.transform.SetPositionAndRotation(new Vector3(x, sampleY(x, z) - 0.14f * scale, z), rotation);
                rock.transform.localScale = Vector3.one * scale;
            }

            bool Clear(float x, float z, float trailGap)
            {
                Vector2 p = new(x, z);
                const float edge = 6f;
                if (x < TerrainOrigin.x + edge || x > TerrainOrigin.x + TerrainSize.x - edge
                    || z < TerrainOrigin.z + edge || z > TerrainOrigin.z + TerrainSize.z - edge) return false;
                if (Vector2.Distance(p, ValleyTrailLayout.Trailhead) < 10f || Vector2.Distance(p, ValleyTrailLayout.Lookout) < 9f) return false;
                if (Vector2.Distance(p, ValleyTrailLayout.CampSite) < 7f) return false;
                if (ValleyTrailLayout.HasCreek(z) && Mathf.Abs(x - ValleyTrailLayout.CreekCenterX(z)) < 4f) return false;
                return TrailDistance(x, z, directSamples, out _) >= trailGap && TrailDistance(x, z, gentleSamples, out _) >= trailGap;
            }

            if (models.Count > 0)
            {
                group = new GameObject("Valley Boulders").transform;
                group.SetParent(parent, false);

                // Frame the approach to the fork without obscuring the cairn or either trail.
                PlaceRock(0, junction.x - 5.1f, junction.y - 6.3f, 50f);
                PlaceRock(1, junction.x - 4.2f, junction.y - 6.9f, 15f);
                PlaceRock(2, junction.x + 4.6f, junction.y - 9f, 95f);
                PlaceRock(0, junction.x + 5.5f, junction.y - 8.3f, 115f);
                PlaceRock(2, junction.x - 4.8f, junction.y - .6f, 30f);
                PlaceRock(1, junction.x - 5.6f, junction.y, 70f);

                // Boulder clusters on the pebble shore of the tarn, leaving the outlet open.
                Vector2 c = ValleyTrailLayout.TarnCenter;
                float yaw = ValleyTrailLayout.TarnYawDegrees * Mathf.Deg2Rad;
                Vector2 outlet = new(ValleyTrailLayout.CreekCenterX(ValleyTrailLayout.CreekStartZ), ValleyTrailLayout.CreekStartZ);
                int shore = 0;
                for (int k = 0; k < 11; k++)
                {
                    float a = Next() * Mathf.PI * 2f;
                    float t = Mathf.Lerp(1.04f, 1.32f, Next() * Next());
                    float u = Mathf.Cos(a) * ValleyTrailLayout.TarnRadiusX * t, v = Mathf.Sin(a) * ValleyTrailLayout.TarnRadiusZ * t;
                    float x = c.x + u * Mathf.Cos(yaw) - v * Mathf.Sin(yaw), z = c.y + u * Mathf.Sin(yaw) + v * Mathf.Cos(yaw);
                    if (Vector2.Distance(new Vector2(x, z), outlet) < 12f || !Clear(x, z, 5f)) continue;
                    int count = 2 + rng.Next(5);
                    for (int j = 0; j < count; j++)
                    {
                        float spread = Mathf.Lerp(1.5f, 5f, Next());
                        float jx = x + Mathf.Lerp(-spread, spread, Next()), jz = z + Mathf.Lerp(-spread, spread, Next());
                        if (ValleyTrailLayout.TarnRadius01(jx, jz) < 1.02f || !Clear(jx, jz, 4f)) continue;
                        PlaceRock(rng.Next(models.Count), jx, jz, 360f * Next(), Mathf.Lerp(.7f, 2.6f, Next() * Next()));
                        shore++;
                    }
                }

                // Rockfall at the foot of the headwall, north of the tarn.
                int talus = 0;
                for (int k = 0; k < 900 && talus < 46; k++)
                {
                    float a = Mathf.Lerp(-.15f, 1.15f, Next()) * Mathf.PI;
                    float r = Mathf.Lerp(80f, 130f, Next());
                    float x = c.x + Mathf.Cos(a) * r, z = c.y + Mathf.Sin(a) * r;
                    float steep = Steep(x, z);
                    if (ValleyTrailLayout.TarnRadius01(x, z) < 1.2f || steep < 9f || steep > 36f || !Clear(x, z, 5f)) continue;
                    PlaceRock(rng.Next(models.Count), x, z, 360f * Next(), Mathf.Lerp(1.3f, 3.2f, Next()));
                    talus++;
                }
                Debug.Log($"[ValleyTrailSceneBuilder] Boulders: {shore} on the tarn shore, {talus} below the headwall.");
            }

            var vertices = new List<Vector3>();
            var triangles = new List<int>();

            // Trailside boulders and accent rocks along the walkable valley, outside the paths.
            for (int i = 0; i < 220; i++)
            {
                float x = Mathf.Lerp(-90f, 120f, Next());
                float z = Mathf.Lerp(-232f, 100f, Next());
                if (!Clear(x, z, 4.4f) || Steep(x, z) > 38f) continue;
                if (ValleyTrailLayout.TarnRadius01(x, z) < 1.05f) continue;

                if (group != null)
                {
                    PlaceRock(rng.Next(models.Count), x, z, 360f * Next(), Mathf.Lerp(.85f, 1.6f, Next()));
                    continue;
                }
                float y = sampleY(x, z);
                float radius = Mathf.Lerp(0.45f, 1.35f, Next());
                AddBoulder(new Vector3(x, y + radius * 0.22f, z), radius, rng, vertices, triangles);
            }

            if (group != null) return;

            var mesh = new Mesh { name = "ValleyRocks" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            CreateMeshObject("Valley Boulders", parent, SaveMeshAsset(mesh, RocksMeshPath),
                new[] { material }, castShadows: true);
        }
        private static void AddBoulder(Vector3 center, float radius, System.Random rng, List<Vector3> vertices, List<int> triangles)
        {
            float sx = radius * Mathf.Lerp(0.85f, 1.35f, (float)rng.NextDouble());
            float sy = radius * Mathf.Lerp(0.55f, 0.95f, (float)rng.NextDouble());
            float sz = radius * Mathf.Lerp(0.85f, 1.35f, (float)rng.NextDouble());
            Quaternion rot = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);

            Vector3 top = center + rot * new Vector3(0f, sy, 0f);
            Vector3 bottom = center + rot * new Vector3(0f, -sy * 0.7f, 0f);
            const int sides = 6;
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                float jitter = Mathf.Lerp(0.82f, 1.15f, (float)rng.NextDouble());
                ring[i] = center + rot * new Vector3(Mathf.Cos(a) * sx * jitter, 0f, Mathf.Sin(a) * sz * jitter);
            }
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = ring[i];
                Vector3 b = ring[(i + 1) % sides];
                AddFace(a, top, b, vertices, triangles);
                AddFace(b, bottom, a, vertices, triangles);
            }
        }

        private static void AddCone(Vector3 baseCenter, float height, float radius, List<Vector3> vertices, List<int> indices)
        {
            const int sides = 5;
            Vector3 tip = baseCenter + Vector3.up * height;
            for (int side = 0; side < sides; side++)
            {
                float angleA = side * 2f * Mathf.PI / sides;
                float angleB = (side + 1) * 2f * Mathf.PI / sides;
                Vector3 a = baseCenter + new Vector3(Mathf.Cos(angleA), 0f, Mathf.Sin(angleA)) * radius;
                Vector3 b = baseCenter + new Vector3(Mathf.Cos(angleB), 0f, Mathf.Sin(angleB)) * radius;
                AddFace(a, tip, b, vertices, indices);
            }
        }

        private static void AddFace(Vector3 a, Vector3 b, Vector3 c, List<Vector3> vertices, List<int> indices)
        {
            indices.Add(vertices.Count);
            vertices.Add(a);
            indices.Add(vertices.Count);
            vertices.Add(b);
            indices.Add(vertices.Count);
            vertices.Add(c);
        }

        private static Mesh SaveMeshAsset(Mesh mesh, string assetPath)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(assetPath);
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
            return AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
        }

        private static void CreateMeshObject(string name, Transform parent, Mesh mesh, Material[] materials, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void SetTransformArray(SerializedProperty arrayProp, Transform[] transforms)
        {
            arrayProp.arraySize = transforms.Length;
            for (int i = 0; i < transforms.Length; i++)
            {
                arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = transforms[i];
            }
        }

        private static void UpdateBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new(MovementScenePath, true),
                new(ScenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static float Ridge(float x, float z, float cx, float cz, float wx, float wz, float height)
        {
            float nx = (x - cx) / wx;
            float nz = (z - cz) / wz;
            return height * Mathf.Exp(-(nx * nx + nz * nz));
        }

        private static float SmoothStep(float edge0, float edge1, float value)
        {
            float t = Mathf.Clamp01((value - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }
    }
}
