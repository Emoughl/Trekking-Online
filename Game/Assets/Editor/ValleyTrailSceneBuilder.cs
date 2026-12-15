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

        private static readonly Vector3 TerrainOrigin = new(-100f, 0f, -80f);
        private static readonly Vector3 TerrainSize = new(200f, 45f, 200f);
        private const int HeightmapResolution = 257;
        private const int AlphamapResolution = 256;

        private static readonly Vector3[] DirectControlPoints =
        {
            new(0f, 4.0f, -34f),
            new(0f, 4.5f, -18f),
            new(-6f, 6.6f, -8f),
            new(-10f, 10.5f, 2f),
            new(-9f, 14.4f, 12.5f),
            new(-5f, 17.5f, 22f),
            new(0f, 18.0f, 32f)
        };

        private static readonly Vector3[] GentleControlPoints =
        {
            new(0f, 4.0f, -34f),
            new(0f, 4.5f, -18f),
            new(14f, 5.4f, -14f),
            new(28f, 7.6f, -4f),
            new(34f, 10.4f, 12f),
            new(30f, 13.5f, 28f),
            new(18f, 16.2f, 36f),
            new(9f, 17.7f, 35f),
            new(0f, 18.0f, 32f)
        };

        private static readonly Color DirectTrailColor = new(0.68f, 0.44f, 0.22f);
        private static readonly Color GentleTrailColor = new(0.22f, 0.53f, 0.68f);
        private static readonly Color ArrowWhiteColor = new(0.99f, 0.96f, 0.85f);
        private static readonly Color LookoutGoldColor = new(0.97f, 0.75f, 0.19f);

        [MenuItem("Trekking Online/Rebuild Valley Trail Scene")]
        public static void BuildScene()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Environment/ValleyTrail"));
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));

            Vector3[] denseDirect = SamplePolyline(DirectControlPoints, 0.75f);
            Vector3[] denseGentle = SamplePolyline(GentleControlPoints, 0.75f);

            TerrainLayer[] layers = CreateTerrainLayers();
            TerrainData terrainData = CreateOrUpdateTerrainData(layers, denseDirect, denseGentle);
            Material terrainMaterial = CreateTerrainMaterial();

            Material directSignMat = CreateLitMaterial(AssetRoot + "/DirectSign.mat", DirectTrailColor, 0.2f);
            Material gentleSignMat = CreateLitMaterial(AssetRoot + "/GentleSign.mat", GentleTrailColor, 0.2f);
            Material arrowMat = CreateLitMaterial(AssetRoot + "/SignArrow.mat", ArrowWhiteColor, 0.15f);
            Material trailheadMat = CreateLitMaterial(AssetRoot + "/TrailheadMarker.mat", ArrowWhiteColor, 0.15f);
            Material lookoutMat = CreateLitMaterial(AssetRoot + "/LookoutMarker.mat", LookoutGoldColor, 0.25f);
            Material creekMat = AssetDatabase.LoadAssetAtPath<Material>(AssetRoot + "/ValleyCreek.mat");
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
            RenderSettings.fogStartDistance = 65f;
            RenderSettings.fogEndDistance = 240f;

            var root = new GameObject("Valley Trail");
            ValleyTrailCourse course = root.AddComponent<ValleyTrailCourse>();

            var terrainObject = new GameObject("Valley Terrain");
            terrainObject.transform.SetParent(root.transform, false);
            terrainObject.transform.position = TerrainOrigin;
            Terrain terrain = terrainObject.AddComponent<Terrain>();
            terrain.terrainData = terrainData;
            terrain.materialTemplate = terrainMaterial;
            terrain.heightmapPixelError = 4f;
            terrain.drawInstanced = false;
            TerrainCollider terrainCollider = terrainObject.AddComponent<TerrainCollider>();
            terrainCollider.terrainData = terrainData;

            float SampleY(float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + TerrainOrigin.y;
            Vector3 OnGround(Vector3 p) => new(p.x, SampleY(p.x, p.z), p.z);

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

            // Place landmark prefabs (GLB-backed when available, otherwise prototype prefabs)
            var landmarksRoot = new GameObject("Landmarks");
            landmarksRoot.transform.SetParent(root.transform, false);
            PlacePrefab(activeShelterPrefab, "Trailhead Shelter", landmarksRoot.transform,
                OnGround(new Vector3(-5.2f, 0f, -35.8f)), Quaternion.Euler(0f, 18f, 0f));
            PlacePrefab(activeLookoutPrefab, "Lookout Platform", landmarksRoot.transform,
                OnGround(new Vector3(3.0f, 0f, 29.2f)), Quaternion.Euler(0f, 155f, 0f));

            // Trailhead and lookout ground markers
            var markersRoot = new GameObject("Markers");
            markersRoot.SetActive(false); // Prototype pads remain available for debugging.
            markersRoot.transform.SetParent(root.transform, false);
            Vector3 trailheadPos = OnGround(DirectControlPoints[0]);
            Vector3 junctionPos = OnGround(DirectControlPoints[1]);
            Vector3 lookoutPos = OnGround(DirectControlPoints[^1]);
            CreateGroundMarker("White Trailhead Marker", markersRoot.transform, trailheadPos, 3.0f, trailheadMat);
            CreateGroundMarker("Golden Lookout Marker", markersRoot.transform, lookoutPos, 3.0f, lookoutMat);

            // Editable waypoint transforms that drive route & field map at runtime
            var waypointsRoot = new GameObject("Waypoints");
            waypointsRoot.transform.SetParent(root.transform, false);
            Transform trailheadT = CreateWaypoint("TrailheadPoint", waypointsRoot.transform, trailheadPos);
            Transform junctionT = CreateWaypoint("JunctionPoint", waypointsRoot.transform, junctionPos);
            Transform lookoutT = CreateWaypoint("LookoutPoint", waypointsRoot.transform, lookoutPos);

            var directGroup = new GameObject("Direct Waypoints");
            directGroup.transform.SetParent(waypointsRoot.transform, false);
            var directTransforms = new Transform[DirectControlPoints.Length];
            for (int i = 0; i < DirectControlPoints.Length; i++)
            {
                directTransforms[i] = CreateWaypoint($"Direct_{i:00}", directGroup.transform, OnGround(DirectControlPoints[i]));
            }

            var gentleGroup = new GameObject("Gentle Waypoints");
            gentleGroup.transform.SetParent(waypointsRoot.transform, false);
            var gentleTransforms = new Transform[GentleControlPoints.Length];
            for (int i = 0; i < GentleControlPoints.Length; i++)
            {
                gentleTransforms[i] = CreateWaypoint($"Gentle_{i:00}", gentleGroup.transform, OnGround(GentleControlPoints[i]));
            }

            // 3D directional signposts at junction, along both routes, and at lookout for return
            var signpostsRoot = new GameObject("Signposts");
            signpostsRoot.transform.SetParent(root.transform, false);

            Vector3 junctionSignPos = OnGround(new Vector3(3.1f, 0f, -16.4f));
            CreateSignpost("Junction Signpost", signpostsRoot.transform, junctionSignPos, timberMat, signpostGlb, new[]
            {
                new SignBoardSpec("Direct Steep Sign", 1.82f, DirectControlPoints[2] - junctionSignPos, directSignMat, arrowMat),
                new SignBoardSpec("Gentle Long Sign", 1.18f, GentleControlPoints[2] - junctionSignPos, gentleSignMat, arrowMat)
            });

            Vector3 directMidSignPos = OnGround(new Vector3(-12.2f, 0f, 2.5f));
            CreateSignpost("Direct Ridge Signpost", signpostsRoot.transform, directMidSignPos, timberMat, signpostGlb, new[]
            {
                new SignBoardSpec("Direct Lookout Sign", 1.72f, DirectControlPoints[4] - directMidSignPos, directSignMat, arrowMat)
            });

            Vector3 gentleCreekSignPos = OnGround(new Vector3(30.4f, 0f, -5.8f));
            CreateSignpost("Gentle Creek Signpost", signpostsRoot.transform, gentleCreekSignPos, timberMat, signpostGlb, new[]
            {
                new SignBoardSpec("Gentle Traverse Sign", 1.72f, GentleControlPoints[4] - gentleCreekSignPos, gentleSignMat, arrowMat)
            });

            Vector3 gentleShoulderSignPos = OnGround(new Vector3(32.5f, 0f, 29.8f));
            CreateSignpost("Gentle Shoulder Signpost", signpostsRoot.transform, gentleShoulderSignPos, timberMat, signpostGlb, new[]
            {
                new SignBoardSpec("Gentle Lookout Sign", 1.72f, GentleControlPoints[6] - gentleShoulderSignPos, gentleSignMat, arrowMat)
            });

            Vector3 lookoutReturnSignPos = OnGround(new Vector3(-3.3f, 0f, 28.4f));
            CreateSignpost("Lookout Return Signpost", signpostsRoot.transform, lookoutReturnSignPos, timberMat, signpostGlb, new[]
            {
                new SignBoardSpec("Return Direct Sign", 1.82f, DirectControlPoints[5] - lookoutReturnSignPos, directSignMat, arrowMat),
                new SignBoardSpec("Return Gentle Sign", 1.18f, GentleControlPoints[7] - lookoutReturnSignPos, gentleSignMat, arrowMat)
            });

            // Scenery: creek water ribbon, valley pine clusters, and trail-side boulders
            var sceneryRoot = new GameObject("Valley Scenery");
            sceneryRoot.transform.SetParent(root.transform, false);

            Mesh creekMesh = SaveMeshAsset(CreateCreekMesh(), CreekMeshPath);
            CreateMeshObject("Mountain Creek", sceneryRoot.transform, creekMesh, new[] { creekMat }, castShadows: false);

            if (!HasPaintedPines(terrainData))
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
                PlaceScenery(cairn, sceneryRoot.transform, OnGround(new Vector3(-2.8f, 0f, -19f)), 0f);
                PlaceScenery(cairn, sceneryRoot.transform, OnGround(new Vector3(-6f, 0f, 12f)), 135f);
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

        private static TerrainLayer[] CreateTerrainLayers()
        {
            return new[]
            {
                CreateTerrainLayer("ValleyMeadow", "leafy_grass", new Color(0.28f, 0.43f, 0.25f), new Color(0.23f, 0.37f, 0.21f), 3.3f, 101),
                CreateTerrainLayer("ValleyRock", "marble_cliff_02", new Color(0.46f, 0.47f, 0.45f), new Color(0.36f, 0.37f, 0.36f), 6.8f, 202),
                CreateTerrainLayer("DirectTrailDirt", "rocky_trail_02", new Color(0.58f, 0.42f, 0.25f), new Color(0.49f, 0.35f, 0.20f), 2.6f, 303),
                CreateTerrainLayer("GentleTrailGravel", "rocky_trail", new Color(0.34f, 0.50f, 0.58f), new Color(0.28f, 0.43f, 0.51f), 2.5f, 404)
            };
        }

        private static TerrainLayer CreateTerrainLayer(string name, string source, Color baseColor, Color accentColor, float tileSize, int seed)
        {
            string texPath = $"{AssetRoot}/{name}Albedo.png";
            string path = $"Assets/Art/Highlands/{source}";
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path + "_Diffuse.jpg");
            if (texture == null) texture = CreateTileTexture(texPath, baseColor, accentColor, seed);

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
            layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path + "_nor_gl.jpg");
            layer.tileSize = new Vector2(tileSize, tileSize);
            layer.tileOffset = Vector2.zero;
            layer.metallic = 0f;
            layer.smoothness = 0.08f;
            EditorUtility.SetDirty(layer);
            return layer;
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
            data.baseMapResolution = 256;
            data.size = TerrainSize;
            data.terrainLayers = layers;

            var heights = new float[HeightmapResolution, HeightmapResolution];
            for (int hz = 0; hz < HeightmapResolution; hz++)
            {
                float z = TerrainOrigin.z + (hz / (float)(HeightmapResolution - 1)) * TerrainSize.z;
                for (int hx = 0; hx < HeightmapResolution; hx++)
                {
                    float x = TerrainOrigin.x + (hx / (float)(HeightmapResolution - 1)) * TerrainSize.x;
                    float worldY = EvaluateTerrainHeight(x, z, directSamples, gentleSamples);
                    heights[hz, hx] = Mathf.Clamp01((worldY - TerrainOrigin.y) / TerrainSize.y);
                }
            }
            data.SetHeights(0, 0, heights);

            // Paint alphamaps (0 = Meadow, 1 = Rock, 2 = Direct Dirt, 3 = Gentle Gravel)
            var alphas = new float[AlphamapResolution, AlphamapResolution, 4];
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

                    ClosestPointOnPolyline(x, z, directSamples, out float directDist, out _, out int directIdx);
                    ClosestPointOnPolyline(x, z, gentleSamples, out float gentleDist, out _, out int gentleIdx);

                    float directWeight = 1f - SmoothStep(1.6f, 2.75f, directDist);
                    float gentleWeight = 1f - SmoothStep(1.75f, 3.0f, gentleDist);

                    // Keep shared trailhead-to-junction approach in warm dirt so the blue trail visually starts at the fork.
                    if (z < -17.5f)
                    {
                        gentleWeight *= SmoothStep(-19.0f, -15.5f, z);
                    }

                    // Keep trailhead and lookout clearings earthy dirt.
                    float trailheadPad = 1f - SmoothStep(4.5f, 7.2f, Vector2.Distance(new Vector2(x, z), new Vector2(0f, -34f)));
                    float lookoutPad = 1f - SmoothStep(4.2f, 6.8f, Vector2.Distance(new Vector2(x, z), new Vector2(0f, 32f)));
                    directWeight = Mathf.Max(directWeight, Mathf.Max(trailheadPad, lookoutPad));

                    // Avoid blue gravel overriding the golden lookout center.
                    gentleWeight *= 1f - lookoutPad;

                    float trailTotal = Mathf.Clamp01(directWeight + gentleWeight);
                    float rockWeight = Mathf.Max(
                        SmoothStep(24f, 35f, steepness),
                        SmoothStep(22f, 29f, height) * 0.85f);
                    float creekBank = 1f - SmoothStep(2.5f, 5.2f, Mathf.Abs(x - ValleyTrailCourse.CreekCenterX(z)));
                    rockWeight = Mathf.Clamp01(Mathf.Max(rockWeight, creekBank * 0.72f)) * (1f - trailTotal);
                    float meadowWeight = Mathf.Clamp01(1f - trailTotal - rockWeight);

                    float sum = meadowWeight + rockWeight + directWeight + gentleWeight;
                    if (sum < 0.0001f)
                    {
                        meadowWeight = 1f;
                        sum = 1f;
                    }

                    alphas[az, ax, 0] = meadowWeight / sum;
                    alphas[az, ax, 1] = rockWeight / sum;
                    alphas[az, ax, 2] = directWeight / sum;
                    alphas[az, ax, 3] = gentleWeight / sum;
                }
            }
            data.SetAlphamaps(0, 0, alphas);
            EditorUtility.SetDirty(data);
            return data;
        }

        private static float EvaluateTerrainHeight(float x, float z, Vector3[] directSamples, Vector3[] gentleSamples)
        {
            // Base valley floor rises gently from south to north.
            float northRise = SmoothStep(-48f, 44f, z) * 13.8f;
            float baseFloor = 3.8f + northRise;

            // Central valley gentle dish + dramatic east/west valley walls + northern alpine backdrop.
            float westWall = SmoothStep(-14f, -72f, x) * 23f;
            float eastWall = SmoothStep(56f, 96f, x) * 24f;
            float northBackdrop = SmoothStep(40f, 98f, z) * 21f;
            float southDip = SmoothStep(-46f, -78f, z) * -2.2f;

            // Extra scenic mountain ridges framing the valley.
            float ridges =
                Ridge(x, z, -52f, 18f, 24f, 34f, 11f) +
                Ridge(x, z, -36f, 68f, 28f, 26f, 12f) +
                Ridge(x, z, 18f, 82f, 32f, 26f, 13f) +
                Ridge(x, z, 68f, 52f, 24f, 34f, 11f) +
                Ridge(x, z, 72f, -10f, 22f, 32f, 9f);

            // Subtle natural hill between the direct spur and gentle contour so the fork feels geographically distinct.
            float centralKnoll = Ridge(x, z, 11f, 8f, 11f, 16f, 3.6f);

            // Multi-octave Perlin roughness for rough valley feel.
            float noiseA = Mathf.PerlinNoise(x * 0.045f + 17.3f, z * 0.045f + 29.1f) - 0.5f;
            float noiseB = Mathf.PerlinNoise(x * 0.12f + 51.7f, z * 0.12f + 13.9f) - 0.5f;
            float roughness = noiseA * 2.4f + noiseB * 0.65f;

            float valleyY = baseFloor + westWall + eastWall + northBackdrop + southDip + ridges + centralKnoll + roughness;

            // Carve creek gorge on the east side.
            float creekDist = Mathf.Abs(x - ValleyTrailCourse.CreekCenterX(z));
            float creekBlend = 1f - SmoothStep(2.2f, 11.0f, creekDist);
            float creekBedY = ValleyTrailCourse.CreekWaterY(z) - 1.1f;
            valleyY = Mathf.Lerp(valleyY, creekBedY, creekBlend);

            // Stamp flat clearings & smooth trail benches cleanly into the valley terrain.
            float wSum = 0f;
            float ySum = 0f;
            float wMax = 0f;

            AccumulatePad(x, z, 0f, -34f, 4.0f, 7.5f, 12.0f, ref wSum, ref ySum, ref wMax);
            AccumulatePad(x, z, 0f, -18f, 4.5f, 3.2f, 6.0f, ref wSum, ref ySum, ref wMax);
            AccumulatePad(x, z, 0f, 32f, 18.0f, 5.5f, 9.2f, ref wSum, ref ySum, ref wMax);

            ClosestPointOnPolyline(x, z, directSamples, out float dDist, out float dHeight, out _);
            float wDirect = 1f - SmoothStep(2.1f, 7.6f, dDist);
            if (wDirect > 0f)
            {
                wSum += wDirect;
                ySum += dHeight * wDirect;
                if (wDirect > wMax) wMax = wDirect;
            }

            ClosestPointOnPolyline(x, z, gentleSamples, out float gDist, out float gHeight, out _);
            float wGentle = 1f - SmoothStep(2.3f, 8.2f, gDist);
            if (wGentle > 0f)
            {
                wSum += wGentle;
                ySum += gHeight * wGentle;
                if (wGentle > wMax) wMax = wGentle;
            }

            if (wSum > 0.0001f)
            {
                float stampedY = ySum / wSum;
                valleyY = Mathf.Lerp(valleyY, stampedY, Mathf.Clamp01(wMax));
            }

            return Mathf.Clamp(valleyY, 0.3f, TerrainSize.y - 0.5f);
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

        private static Mesh CreateCreekMesh()
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const int segments = 90;
            const float halfWidth = 3.1f;

            for (int i = 0; i < segments; i++)
            {
                float z0 = Mathf.Lerp(TerrainOrigin.z, TerrainOrigin.z + TerrainSize.z, i / (float)segments);
                float z1 = Mathf.Lerp(TerrainOrigin.z, TerrainOrigin.z + TerrainSize.z, (i + 1) / (float)segments);
                Vector3 c0 = new(ValleyTrailCourse.CreekCenterX(z0), ValleyTrailCourse.CreekWaterY(z0), z0);
                Vector3 c1 = new(ValleyTrailCourse.CreekCenterX(z1), ValleyTrailCourse.CreekWaterY(z1), z1);

                Vector3 a = c0 + Vector3.left * halfWidth;
                Vector3 b = c1 + Vector3.left * halfWidth;
                Vector3 c = c0 + Vector3.right * halfWidth;
                Vector3 d = c1 + Vector3.right * halfWidth;

                AddFace(a, b, c, vertices, triangles);
                AddFace(c, b, d, vertices, triangles);
            }

            var mesh = new Mesh { name = "ValleyCreek" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreatePinesMesh(Func<float, float, float> sampleY, Vector3[] directSamples, Vector3[] gentleSamples)
        {
            var vertices = new List<Vector3>();
            var subMeshes = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            var rng = new System.Random(137);

            for (int i = 0; i < 650; i++)
            {
                float x = Mathf.Lerp(-86f, 88f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-66f, 102f, (float)rng.NextDouble());

                // Keep trail corridors, clearings, creek bed, and high alpine rock peaks clear of pines.
                if (Vector2.Distance(new Vector2(x, z), new Vector2(0f, -34f)) < 11.5f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(0f, 32f)) < 10.5f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(0f, -18f)) < 7.0f) continue;
                if (Mathf.Abs(x - ValleyTrailCourse.CreekCenterX(z)) < 5.5f) continue;

                ClosestPointOnPolyline(x, z, directSamples, out float dDist, out _, out _);
                if (dDist < 5.2f) continue;
                ClosestPointOnPolyline(x, z, gentleSamples, out float gDist, out _, out _);
                if (gDist < 5.4f) continue;

                float y = sampleY(x, z);
                if (y > 26.5f) continue;

                float height = Mathf.Lerp(2.8f, 6.2f, (float)rng.NextDouble());
                Vector3 basePos = new(x, y - 0.15f, z);
                AddCone(basePos, height * 0.55f, height * 0.068f, vertices, subMeshes[0]);
                int foliage = 1 + rng.Next(3);
                AddCone(basePos + Vector3.up * (height * 0.24f), height * 0.56f, height * 0.25f, vertices, subMeshes[foliage]);
                AddCone(basePos + Vector3.up * (height * 0.48f), height * 0.52f, height * 0.19f, vertices, subMeshes[foliage]);
            }

            var mesh = new Mesh { name = "ValleyPines", subMeshCount = subMeshes.Length };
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

        private static bool HasPaintedPines(TerrainData data)
        {
            if (data.treeInstanceCount == 0) return false;

            var prototypes = data.treePrototypes;
            var trees = data.treeInstances;
            for (int i = 1; i <= 3; i++)
            {
                GameObject pine = LoadSceneryModel($"pine_tree_{i:00}");
                if (pine == null) continue;
                for (int index = 0; index < prototypes.Length; index++)
                {
                    // Terrain uses LODGroup variants of the imported GLB to avoid legacy billboards.
                    GameObject prefab = prototypes[index].prefab;
                    if (prefab == null || (prefab != pine &&
                        PrefabUtility.GetCorrespondingObjectFromOriginalSource(prefab) != pine)) continue;
                    if (Array.Exists(trees, tree => tree.prototypeIndex == index)) return true;
                }
            }
            return false;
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

            void PlaceRock(int variant, float x, float z, float yaw)
            {
                var prefab = models[variant % models.Count];
                var rock = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                Vector3 normal = terrainData.GetInterpolatedNormal(
                    (x - TerrainOrigin.x) / TerrainSize.x, (z - TerrainOrigin.z) / TerrainSize.z);
                var rotation = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, yaw, 0f);
                rock.transform.SetPositionAndRotation(new Vector3(x, sampleY(x, z) - 0.14f, z), rotation);
            }

            if (models.Count > 0)
            {
                group = new GameObject("Valley Boulders").transform;
                group.SetParent(parent, false);

                // Frame the approach to the fork without obscuring the cairn or either trail.
                PlaceRock(0, -5.1f, -24.3f, 50f);
                PlaceRock(1, -4.2f, -24.9f, 15f);
                PlaceRock(2, 4.6f, -27f, 95f);
                PlaceRock(0, 5.5f, -26.3f, 115f);
                PlaceRock(2, -4.8f, -18.6f, 30f);
                PlaceRock(1, -5.6f, -18f, 70f);
            }

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var rng = new System.Random(509);

            // Place low-poly trailside boulders and fork/ridge accent rocks outside the walkable path.
            for (int i = 0; i < 120; i++)
            {
                float x = Mathf.Lerp(-65f, 75f, (float)rng.NextDouble());
                float z = Mathf.Lerp(-50f, 70f, (float)rng.NextDouble());
                if (Vector2.Distance(new Vector2(x, z), new Vector2(0f, -34f)) < 10f) continue;
                if (Vector2.Distance(new Vector2(x, z), new Vector2(0f, 32f)) < 9f) continue;

                ClosestPointOnPolyline(x, z, directSamples, out float dDist, out _, out _);
                ClosestPointOnPolyline(x, z, gentleSamples, out float gDist, out _, out _);
                if (dDist < 4.2f || gDist < 4.4f) continue;

                if (group != null)
                {
                    PlaceRock(rng.Next(models.Count), x, z, 360f * (float)rng.NextDouble());
                    continue;
                }
                float y = sampleY(x, z);
                float radius = Mathf.Lerp(0.45f, 1.35f, (float)rng.NextDouble());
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
