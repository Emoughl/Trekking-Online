using System;
using System.Collections.Generic;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    public sealed class ValleyTrailCourse : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Terrain valleyTerrain;
        [SerializeField] private Material hikerMaterial;
        [SerializeField] private Transform trailheadPoint;
        [SerializeField] private Transform junctionPoint;
        [SerializeField] private Transform lookoutPoint;
        [SerializeField] private Transform[] directWaypoints;
        [SerializeField] private Transform[] gentleWaypoints;

        [Header("Optional Custom 3D Model (.glb / Prefab)")]
        [SerializeField] private GameObject customHikerModelPrefab;

        [SerializeField] private GameObject expeditionPack;
        [SerializeField] private GameObject trailLabel;
        [SerializeField] private Material alpineSky;
        [SerializeField] private Material meadowMaterial;
        [SerializeField] private Material creekBankMaterial;
        [SerializeField] private Material campMaterial;
        [SerializeField] private Material timberMaterial;
        [Header("Creek footbridge (prototype, developer config)")]
        [SerializeField] private bool creekBridgeEnabled = true;
        [SerializeField] private bool creekReturnBridgeEnabled = true;
        private bool creekBridgeBuilt;
        private bool creekReturnBridgeBuilt;
        private ValleyCreekGuide creekGuide;
        private readonly List<Mesh> sceneryMeshes = new();

        [Header("Trail & Map Tuning")]
        [SerializeField] private float trailCorridorHalfWidth = 4.6f;
        [SerializeField] private float onTrailSurfaceHalfWidth = 3.6f;
        [SerializeField] private float arrivalHalfExtent = 1.6f;
        [SerializeField] private float arrivalHeight = 1.4f;
        [SerializeField] private float mapPadding = 22f;
        [SerializeField] private float creekHalfWidth = 3.0f;

        // Developer-only World Clock setup (DEC-002). 07:00 is the documented prototype morning and 12x the GDD's
        // proposed playtest default; both can be changed here. Invalid values fall back to 07:00 / 12x.
        [Header("World Clock (prototype, developer config)")]
        [SerializeField, Range(0, 23)] private int worldClockStartHour = WorldClock.DefaultStartHour;
        [SerializeField, Range(0, 59)] private int worldClockStartMinute = WorldClock.DefaultStartMinute;
        [SerializeField] private float worldClockRate = WorldClock.DefaultRate;

        // Developer-only daylight preview (default OFF: lighting and play are unchanged). When on, it drives only the
        // rotation and intensity of the directional Light assigned here, from the World Clock. Nothing is searched for:
        // assign the scene's "Sun" in the Inspector. Preview values are placeholders, not final art or a player setting.
        [Header("Daylight preview (prototype, developer only)")]
        [SerializeField] private bool daylightPreviewEnabled;
        [SerializeField] private Light daylightPreviewSun;

        // ValleyTrail rain foundation: one shower per hike near the junction (PrototypeValleyWeather). The weather and
        // wetness logic always runs; this only switches the optional local rain particles.
        [Header("Weather (prototype, developer config)")]
        [SerializeField] private bool rainParticlesEnabled = true;

        // Internal staging only: the authored scene does not enable this while water, pose and Continue
        // acceptance are outstanding. No menu, auto-enable, scene or asset change.
        [SerializeField] private bool enableTarnSwimPilot = false;

        private Vector3 resolvedTrailhead;
        private Vector3 resolvedLookout;
        private Vector3[] resolvedDirectTrail;
        private Vector3[] resolvedGentleTrail;
        private bool campRestEnabled;
        private Transform trailheadShelter;
        private ValleyPortableShelter portableShelter;

        // Covered part of the trailhead lean-to (ValleyTrailheadShelter.prefab / trailhead_shelter.glb, local metres):
        // deck 3.4 x 2.5 m, back wall inner face at z -1.05, corner posts at x +-1.46, roof ~2.6 m up reaching z +1.37
        // (open front +Z). The hiker's centre must be on the deck under the roof: inside the posts, a capsule radius off
        // the back wall, 0.4 m inside the roof's front edge, and standing on (not above) the deck.
        private const float ShelterHalfWidth = 1.30f;
        private const float ShelterBackZ = -.55f;
        private const float ShelterFrontZ = .95f;
        private const float ShelterMinY = -.35f;
        private const float ShelterMaxY = 1.0f;

        // F refill zones (unchanged values): around the trailhead, and a band either side of the creek centre line.
        private const float TrailheadWaterRadius = 8.5f;
        private const float CreekWaterReach = 6.5f;

        public Terrain ValleyTerrain => valleyTerrain;

        // The creek and tarn come from ValleyTrailLayout, which the scene builder also uses.
        public static float CreekCenterX(float z) => ValleyTrailLayout.CreekCenterX(z);

        public static float CreekWaterY(float z) => ValleyTrailLayout.CreekWaterY(z);

        // Off-trail surface labels from the painted terrain layers (0 meadow, 1 rock, 4 scree, 5 snow).
        private float[,,] surfaceWeights;
        private const string AuthoredRockLayerName = "ValleyRock";
        private const float MinAuthoredRockWeight = .65f;
        private int wetRockLayer = -1;
        private Vector3 wetRockOrigin;
        private Vector2 wetRockInverseSize;
        private static readonly string[] SurfaceLabels = { "Đồng cỏ", "Sườn đá", null, null, "Bãi sỏi", "Tuyết" };

        private void Awake()
        {
            if (valleyTerrain == null)
            {
                valleyTerrain = FindFirstObjectByType<Terrain>();
            }

            Vector2 t = ValleyTrailLayout.Trailhead, j = ValleyTrailLayout.Junction, l = ValleyTrailLayout.Lookout;
            resolvedTrailhead = SnapToTerrain(trailheadPoint != null ? trailheadPoint.position : new Vector3(t.x, 0f, t.y));
            Vector3 junction = SnapToTerrain(junctionPoint != null ? junctionPoint.position : new Vector3(j.x, 0f, j.y));
            resolvedLookout = SnapToTerrain(lookoutPoint != null ? lookoutPoint.position : new Vector3(l.x, 0f, l.y));
            if (valleyTerrain != null && valleyTerrain.terrainData != null && valleyTerrain.terrainData.alphamapLayers >= 6)
            {
                TerrainData data = valleyTerrain.terrainData;
                surfaceWeights = data.GetAlphamaps(0, 0, data.alphamapWidth, data.alphamapHeight);
                CacheWetRockLayer(data);
            }

            resolvedDirectTrail = ResolveTrailPoints(directWaypoints, resolvedTrailhead, resolvedLookout);
            resolvedGentleTrail = ResolveTrailPoints(gentleWaypoints, resolvedTrailhead, resolvedLookout);

            PrototypeRoute route = gameObject.AddComponent<PrototypeRoute>();
            PrototypeFieldMap fieldMap = gameObject.AddComponent<PrototypeFieldMap>();

            route.SetTrailCorridors(
                ExtractMiddleSection(resolvedDirectTrail),
                ExtractMiddleSection(resolvedGentleTrail),
                trailCorridorHalfWidth);

            ConfigureFieldMap(fieldMap, resolvedDirectTrail, resolvedGentleTrail, junction);

            PrototypeWalker player = PrototypeRig.SpawnPlayer(resolvedTrailhead, hikerMaterial, customHikerModelPrefab);
            player.ConfigureTrekkingMode(true, SampleSurface);
            player.ConfigureCrouch(IsInCreekOrTarn); // ValleyTrail-only crouch; its water gate
            route.SetJunctionCheckpoint(junction, Mathf.Max(arrivalHalfExtent, 3.2f), Mathf.Max(arrivalHeight, 2.0f));
            route.Initialize(player, resolvedTrailhead, resolvedLookout, arrivalHalfExtent, arrivalHeight);

            // The cirque headwall is up to ~450 m from the trailhead: see it through the haze.
            PrototypeOrbitCamera orbitCamera = PrototypeRig.CreateFollowCamera(
                player.transform,
                farClipPlane: 900f,
                fogStartDistance: 60f,
                fogEndDistance: 620f);
            PrototypeHikerVisual hikerVisual = player.GetComponentInChildren<PrototypeHikerVisual>();
            if (hikerVisual != null)
            {
                hikerVisual.SetGround(valleyTerrain);
                hikerVisual.EquipPack(expeditionPack);
            }
            orbitCamera.ConfigureValleyCamera(hikerVisual != null ? hikerVisual.gameObject : null, enableSmoothing: true, ground: valleyTerrain);
            player.SetOrbitCamera(orbitCamera);
            fieldMap.Initialize(player, orbitCamera, route);

            PrototypeSurvival survival = gameObject.AddComponent<PrototypeSurvival>();
            TerrainCollider refillTerrain = valleyTerrain != null ? valleyTerrain.GetComponent<TerrainCollider>() : null;
            CharacterController refillCapsule = player.GetComponent<CharacterController>();
            if (refillTerrain != null && refillCapsule != null)
                survival.SetTrailRationSupport(() => HasDryCreekBankSupport(refillCapsule, refillTerrain)
                    && !IsInCreekOrTarn(player.transform.position.x, player.transform.position.z));
            survival.Initialize(player, orbitCamera, IsAtRestSpot, IsAtWaterSource);
            survival.SetCreekFilterSource(IsCreekRefillZone, () => HasDryCreekBankSupport(refillCapsule, refillTerrain));
            player.SetSurvival(survival);

            PrototypeControls controls = gameObject.AddComponent<PrototypeControls>();
            controls.Initialize(player, fieldMap);
            controls.EnableExtendedControls(orbitCamera, survival);
            player.SetControls(controls);
            if (hikerVisual != null && hikerVisual.HasPoleGrip && valleyTerrain != null
                && valleyTerrain.TryGetComponent(out TerrainCollider poleFloor))
            {
                var pole = gameObject.AddComponent<ValleyTrekkingPole>();
                if (pole.Initialize(player, orbitCamera, survival, controls, hikerVisual, poleFloor, IsInCreekOrTarn, hikerMaterial))
                {
                    player.SetTrekkingPole(pole);
                    controls.SetTrekkingPole(pole);
                }
                else Destroy(pole);
            }

            PrototypeWorldClock worldClock = gameObject.AddComponent<PrototypeWorldClock>();
            worldClock.Configure(worldClockStartHour, worldClockStartMinute, worldClockRate);

            PrototypeGpsWatch gpsWatch = gameObject.AddComponent<PrototypeGpsWatch>();
            gpsWatch.Initialize(player, route, fieldMap, survival, resolvedTrailhead.y);

            PrototypeJournal journal = gameObject.AddComponent<PrototypeJournal>();
            journal.Initialize(route, fieldMap, survival);

            PrototypeCompass compass = gameObject.AddComponent<PrototypeCompass>();
            compass.Initialize(player, route, fieldMap);

            // T: raised-wrist GPS over the same watch readings. The view is the temporary IMGUI stand-in for the 3D wrist.
            PrototypeWristGps wristGps = gameObject.AddComponent<PrototypeWristGps>();
            wristGps.Initialize(player, orbitCamera, gpsWatch, fieldMap, survival);
            gameObject.AddComponent<PrototypeWristGpsView>();
            // Q: session-only headlamp at the hiker's head; off at start and after every R new trip or F9 restore.
            var headlamp = gameObject.AddComponent<ValleyHeadlamp>();
            if (headlamp.Initialize(player, orbitCamera, wristGps, survival, hikerVisual))
            {
                controls.SetHeadlamp(headlamp);
                ValleyHeadlampWear.TryInstall(hikerVisual, customHikerModelPrefab);
            }
            else Destroy(headlamp);
            if (lookoutPoint != null && valleyTerrain != null)
                gameObject.AddComponent<PrototypeLookoutPhoto>().Initialize(player, orbitCamera, survival, resolvedLookout);

            PrototypeActiveTrip activeTrip = gameObject.AddComponent<PrototypeActiveTrip>();
            activeTrip.Initialize(player, route, survival, worldClock, orbitCamera, fieldMap, journal, valleyTerrain);
            survival.SetActiveTripHelp(activeTrip);

            // Overlay both faces of the existing model without changing the source GLB.
            Transform signs = transform.Find("Signposts");
            PrototypeTrailSurvey survey = gameObject.AddComponent<PrototypeTrailSurvey>();
            survey.Initialize(player, orbitCamera, fieldMap, survival, worldClock, journal, controls, resolvedTrailhead, signs);
            survival.SetTrailSurvey(survey);
            activeTrip.SetTrailSurvey(survey);
            if (trailLabel != null && signs != null)
            {
                foreach (Transform sign in signs)
                {
                    Transform board = sign.Find("Signpost Model");
                    if (board != null) Instantiate(trailLabel, board, false);
                }
            }

            EnsureSunLight();
            if (alpineSky != null)
            {
                RenderSettings.skybox = alpineSky;
                RenderSettings.fogColor = new Color(.73f, .81f, .86f);
                RenderSettings.fogStartDistance = 45f;
                RenderSettings.fogEndDistance = 640f;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.68f,.75f,.85f);
                RenderSettings.ambientEquatorColor = new Color(.48f,.52f,.53f);
                RenderSettings.ambientGroundColor = new Color(.43f,.38f,.30f);
                Light sun = RenderSettings.sun;
                sun.transform.rotation = Quaternion.Euler(31f, -54f, 0f);
                sun.color = new Color(1f, .94f, .84f);
                sun.intensity = 1.42f;
            }
            if (lookoutPoint != null && valleyTerrain != null)
                gameObject.AddComponent<ValleySummitFog>().Initialize(worldClock, player.transform,
                    orbitCamera.GetComponent<Camera>(), resolvedLookout);
            // After the course has set its own sun look, so the preview's restore point is that look.
            if (daylightPreviewEnabled)
            {
                gameObject.AddComponent<PrototypeDaylightPreview>().Initialize(worldClock, daylightPreviewSun);
            }
            Transform scenery = transform.Find("Valley Scenery");
            bool camp = valleyTerrain != null && campMaterial != null && scenery != null
                && ValleyCampsite.SiteIsClear(resolvedGentleTrail, resolvedDirectTrail);
            if (camp)
            {
                new ValleyCampsite(valleyTerrain).Build(scenery, campMaterial, sceneryMeshes);
                campRestEnabled = true;
                Vector2 rest = ValleyCampsite.RestCenter;
                fieldMap.SetRestSpot(new Vector3(rest.x, SampleGroundHeight(rest.x, rest.y), rest.y));
                survival.SetPlaceHints(CampCue, p => campRestEnabled && ValleyCampsite.IsInRestArea(p) ? "ghế khu trại" : null);
                survival.SetTentRest(worldClock.Clock, p => ValleyCampsite.IsInsideTent(p)
                    && Mathf.Abs(p.y - SampleGroundHeight(p.x, p.z)) <= .35f);
                // B camp meal: the same bench rest pad (already outside the tent), standing on its own ground.
                // Dry footing, stillness and the reserve itself come from the existing ration support.
                if (survival.TrailEnergyEnabled)
                    survival.SetCampMealPad(p => campRestEnabled && ValleyCampsite.IsInRestArea(p)
                        && !ValleyCampsite.IsInsideTent(p) && Mathf.Abs(p.y - SampleGroundHeight(p.x, p.z)) <= .35f);
            }
            // Optional timber footbridge over the creek, off the original bank trail. Only where the terrain still matches its site.
            if (creekBridgeEnabled && timberMaterial != null && scenery != null && ValleyCreekBridge.SiteIsClear(valleyTerrain))
            {
                ValleyCreekBridge.Build(scenery, timberMaterial, valleyTerrain, sceneryMeshes);
                creekBridgeBuilt = true;
                fieldMap.SetBridgeLandmark(new Vector3((ValleyCreekBridge.DeckWestX + ValleyCreekBridge.DeckEastX) * .5f,
                    ValleyCreekBridge.DeckTopY, ValleyCreekBridge.DeckZ));
            }
            // After the camp: rain cover comes from the real roofed places in the scene (trailhead lean-to, camp tent).
            trailheadShelter = transform.Find("Landmarks/Trailhead Shelter");
            string shelterHint = trailheadShelter != null ? "Có thể đứng trú dưới mái lán ở trạm."
                : camp ? "Lều ở khu trại che được nếu ngồi nghỉ (E) bên trong." : null;
            PrototypeValleyWeather weather = gameObject.AddComponent<PrototypeValleyWeather>();
            bool canCarryShelter = valleyTerrain != null && scenery != null && campMaterial != null;
            Func<Vector3, bool, bool> rainCover = trailheadShelter != null || camp || canCarryShelter ? IsCoveredFromRain : null;
            weather.Initialize(player, route, survival, worldClock, junction,
                rainCover, shelterHint, orbitCamera.transform, rainParticlesEnabled);
            weather.FitRainShell(hikerVisual);
            controls.SetRainShellWeather(weather);
            activeTrip.SetWeather(weather);
            // Same coat state and the same roof/tent cover the weather uses, so recovery and wetting never disagree.
            survival.SetWetCoatRecovery(() => weather.Model.OuterWetness01, rainCover);
            // Cold-and-wet warning: live air estimate from the GPS watch's relative elevation; hint only.
            weather.SetColdExposureGps(gpsWatch);
            survival.SetColdExposureWarning(() => weather.ColdExposureWarning);
            if (valleyTerrain != null && meadowMaterial != null)
            {
                // Grass only where it is seen up close: within reach of the trails and clearings, below the grass line.
                // Far tiles are hidden by distance from the rendering camera; near grass keeps its full density.
                var grassTiles = new List<Renderer>();
                ValleyMeadow.Populate(valleyTerrain, meadowMaterial, sceneryMeshes, camp ? ValleyCampsite.IsCleared : null,
                    NearTrailPatch, ValleyTrailLayout.GrassMaxY, grassTiles);
                ValleyGrassCulling.Attach(gameObject, grassTiles);
                Transform creek = transform.Find("Valley Scenery/Mountain Creek");
                if (creek != null && creekBankMaterial != null)
                    new ValleyCreekBanks(valleyTerrain).Populate(creek, creekBankMaterial, meadowMaterial, sceneryMeshes);
            }

            // The original Gentle alignment is still the source for the two physical site checks.
            if (creekBridgeBuilt && creekReturnBridgeEnabled && player.TryGetComponent(out CharacterController hiker)
                && ValleyCreekBridge.ReturnSiteIsClear(valleyTerrain, hiker, resolvedGentleTrail))
            {
                ValleyCreekBridge.BuildReturnLink(scenery, timberMaterial, valleyTerrain, sceneryMeshes);
                creekReturnBridgeBuilt = true;
            }

            // Publish once before Start (profile/GPS caches), without rebuilding relief or moving
            // the already surveyed refill marker. Keep the original west-bank line walkable.
            if (creekBridgeBuilt && creekReturnBridgeBuilt)
            {
                creekGuide = ValleyCreekGuide.FromScene(scenery, resolvedGentleTrail, SampleGroundHeight);
                if (creekGuide != null)
                {
                    route.CreekGuide = creekGuide;
                    fieldMap.SetTrails(resolvedDirectTrail, creekGuide.Trail);
                    ValleyCreekBlazes.Build(scenery, signs, creekGuide, resolvedGentleTrail, SampleGroundHeight, timberMaterial, sceneryMeshes);
                }
            }

            if (valleyTerrain != null && valleyTerrain.TryGetComponent(out TerrainCollider walkableTerrain))
            {
                ValleyMoraineErratic.TryBuild(scenery, valleyTerrain, walkableTerrain,
                    resolvedDirectTrail, resolvedGentleTrail, creekGuide?.Trail, resolvedLookout, trailCorridorHalfWidth);
                // Optional crouch passage: checks its own site and art, and removes itself whole on any failure.
                if (scenery != null && campMaterial != null && player.TryGetComponent(out CharacterController deadfallHiker))
                    ValleyDeadfallSite.TryBuild(scenery, valleyTerrain, walkableTerrain, deadfallHiker, campMaterial,
                        IsShelterSiteProtected, IsInCreekOrTarn);
                // Both cues use the one listener supplied by PrototypeRig and the existing exposed rain sample.
                AudioListener listener = orbitCamera.GetComponent<AudioListener>();
                if (lookoutPoint != null)
                    ValleyLookoutWind.TryCreate(transform, player.transform, resolvedLookout, survival, listener);
                Func<double> exposedRain = () => weather.IsSheltered ? 0d : weather.Model.Intensity01;
                if (wetRockLayer >= 0)
                {
                    ValleyWetRockScrape scrape = ValleyWetRockScrape.Create(transform, listener);
                    player.ConfigureWetRock(walkableTerrain, IsExposedAuthoredRock, exposedRain, scrape);
                    ValleyWetRockSheen.TryCreate(scenery != null ? scenery : transform, valleyTerrain,
                        surfaceWeights, wetRockLayer, weather);
                }
                player.SetFootfalls(ValleyTrailFootfalls.Create(transform, listener, valleyTerrain, walkableTerrain,
                    scenery, creekBridgeBuilt, creekReturnBridgeBuilt, surfaceWeights, IsExposedAuthoredRock, exposedRain));
                Transform tarn = scenery != null ? scenery.Find("Cirque Tarn") : null;
                ValleyTarnWading tarnWading = ValleyTarnWading.FromScene(walkableTerrain, tarn);
                player.SetTarnWading(tarnWading);
                if (enableTarnSwimPilot)
                    player.EnableTarnSurfaceSwimPilot(tarnWading);
                ValleyTarnWake.Attach(tarn, tarnWading, player, controls, survival);
                if (ValleyCreekBankWayfinding.TryBuild(scenery, signs, walkableTerrain, resolvedGentleTrail, creekGuide,
                    SampleGroundHeight, IsCreekRefillZone, IsDryCreekBankPoint, timberMaterial, sceneryMeshes, out Vector3 bankPin))
                    fieldMap.AddCreekBankWaterPoint(bankPin);
                if (canCarryShelter)
                {
                    portableShelter = gameObject.AddComponent<ValleyPortableShelter>();
                    portableShelter.Initialize(player, survival, walkableTerrain, scenery, campMaterial,
                        IsInCreekOrTarn, IsShelterSiteProtected);
                    controls.SetPortableShelter(portableShelter);
                }
            }
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in sceneryMeshes) Destroy(mesh);
        }

        public float SampleGroundHeight(float x, float z)
        {
            if (valleyTerrain == null)
            {
                return 0f;
            }
            return valleyTerrain.SampleHeight(new Vector3(x, 0f, z)) + valleyTerrain.transform.position.y;
        }

        private bool IsOnBuiltCreekDeck(Vector3 position) =>
            (creekBridgeBuilt && ValleyCreekBridge.IsOnDeck(position))
            || (creekReturnBridgeBuilt && ValleyCreekBridge.IsOnReturnDeck(position));

        private PrototypeWalker.SurfaceInfo SampleSurface(Vector3 worldPosition)
        {
            if (IsOnBuiltCreekDeck(worldPosition))
            {
                bool guided = creekGuide != null && creekGuide.CanFollow(worldPosition, onTrailSurfaceHalfWidth);
                return new PrototypeWalker.SurfaceInfo("Cầu gỗ", 1f, 1f, isOffTrail: !guided);
            }
            if (HorizontalDistance(worldPosition, resolvedTrailhead) <= 7.5f)
            {
                return new PrototypeWalker.SurfaceInfo("Trạm nghỉ", 1f, 0.9f, isOffTrail: false);
            }
            if (HorizontalDistance(worldPosition, resolvedLookout) <= 6.8f)
            {
                return new PrototypeWalker.SurfaceInfo("Đài ngắm cảnh", 1f, 0.9f, isOffTrail: false);
            }

            float directDist = DistanceToPolylineXZ(worldPosition, resolvedDirectTrail);
            float gentleDist = DistanceToPolylineXZ(worldPosition, resolvedGentleTrail);
            if (directDist <= onTrailSurfaceHalfWidth || gentleDist <= onTrailSurfaceHalfWidth)
            {
                return directDist <= gentleDist
                    ? new PrototypeWalker.SurfaceInfo("Đường đất", 1f, 1f, isOffTrail: false)
                    : new PrototypeWalker.SurfaceInfo("Đường sỏi", 1f, 1f, isOffTrail: false);
            }

            // The two approaches and connecting bank are guided, not repainted gravel.
            if (creekGuide != null && creekGuide.CanFollow(worldPosition, onTrailSurfaceHalfWidth)
                && DistanceToPolylineXZ(worldPosition, creekGuide.Crossing) <= onTrailSurfaceHalfWidth)
                return new PrototypeWalker.SurfaceInfo(OffTrailLabel(worldPosition), 1f, 1f, isOffTrail: false);

            return new PrototypeWalker.SurfaceInfo(OffTrailLabel(worldPosition), 0.84f, 1.25f, isOffTrail: true);
        }

        private string OffTrailLabel(Vector3 worldPosition)
        {
            if (surfaceWeights == null || valleyTerrain == null) return worldPosition.y > 90f ? "Sườn đá" : "Đồng cỏ";
            Vector3 local = worldPosition - valleyTerrain.transform.position;
            Vector3 size = valleyTerrain.terrainData.size;
            int width = surfaceWeights.GetLength(1), height = surfaceWeights.GetLength(0);
            int ax = Mathf.Clamp((int)(local.x / size.x * width), 0, width - 1);
            int az = Mathf.Clamp((int)(local.z / size.z * height), 0, height - 1);
            int best = 0;
            for (int layer = 1; layer < SurfaceLabels.Length; layer++)
            {
                if (SurfaceLabels[layer] != null && surfaceWeights[az, ax, layer] > surfaceWeights[az, ax, best]) best = layer;
            }
            return SurfaceLabels[best];
        }

        private void CacheWetRockLayer(TerrainData data)
        {
            // Use the actual named terrain asset, not the translated label, slope or either trail identity.
            Vector3 size = data.size;
            if (!(float.IsFinite(size.x) && float.IsFinite(size.z) && size.x > 0f && size.z > 0f)) return;

            TerrainLayer[] layers = data.terrainLayers;
            if (layers == null || layers.Length != surfaceWeights.GetLength(2)) return;
            int unique = -1;
            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i] == null || !string.Equals(layers[i].name, AuthoredRockLayerName, StringComparison.Ordinal))
                    continue;
                if (unique >= 0) return; // Ambiguous authoring remains neutral.
                unique = i;
            }
            wetRockLayer = unique;
            wetRockOrigin = valleyTerrain.transform.position;
            wetRockInverseSize = new Vector2(1f / size.x, 1f / size.z);
        }

        private bool IsExposedAuthoredRock(Vector3 terrainContact)
        {
            if (wetRockLayer < 0 || surfaceWeights == null) return false;
            float u = (terrainContact.x - wetRockOrigin.x) * wetRockInverseSize.x;
            float v = (terrainContact.z - wetRockOrigin.z) * wetRockInverseSize.y;
            if (!(u >= 0f && u < 1f && v >= 0f && v < 1f)) return false;
            int x = (int)(u * surfaceWeights.GetLength(1));
            int z = (int)(v * surfaceWeights.GetLength(0));
            // Wet rock is separate from an inundated creek bed or tarn (including the ice area). The loose
            // scree/snow layers aren't candidates, and proximity to a refill point isn't a surface property.
            return HasDominantAuthoredRock(surfaceWeights, x, z, wetRockLayer)
                && !IsInCreekOrTarn(terrainContact.x, terrainContact.z);
        }

        internal static bool HasDominantAuthoredRock(float[,,] weights, int x, int z, int rockLayer)
        {
            if (weights == null || (uint)x >= (uint)weights.GetLength(1) || (uint)z >= (uint)weights.GetLength(0)
                || (uint)rockLayer >= (uint)weights.GetLength(2)) return false;
            float rock = weights[z, x, rockLayer];
            if (!(rock >= MinAuthoredRockWeight && rock <= 1f)) return false;
            for (int layer = 0; layer < weights.GetLength(2); layer++)
            {
                if (layer == rockLayer) continue;
                float other = weights[z, x, layer];
                if (!(other >= 0f && other < rock)) return false;
            }
            return true;
        }

        private bool NearTrailPatch(Rect patch)
        {
            Vector3 c = new(patch.center.x, 0f, patch.center.y);
            float reach = 34f + patch.width * .71f;
            return DistanceToPolylineXZ(c, resolvedDirectTrail) <= reach
                || DistanceToPolylineXZ(c, resolvedGentleTrail) <= reach
                || HorizontalDistance(c, resolvedTrailhead) <= reach + 10f
                || HorizontalDistance(c, resolvedLookout) <= reach + 10f;
        }

        private bool IsAtRestSpot(Vector3 worldPosition)
        {
            return HorizontalDistance(worldPosition, resolvedTrailhead) <= 8.5f
                || HorizontalDistance(worldPosition, resolvedLookout) <= 8.0f
                || (campRestEnabled && ValleyCampsite.IsInRestArea(worldPosition));
        }

        // Camp discovery cue for the E hotbar slot: only near the campsite, with a clear line of sight to the bench.
        private PrototypeSurvival.PlaceCue CampCue(Vector3 worldPosition)
        {
            if (!campRestEnabled) return PrototypeSurvival.PlaceCue.None;
            if (ValleyCampsite.IsInRestArea(worldPosition)) return PrototypeSurvival.PlaceCue.Here;
            Vector2 rest = ValleyCampsite.RestCenter;
            float d = Vector2.Distance(new Vector2(worldPosition.x, worldPosition.z), rest);
            if (d > ValleyCampsite.HintRadius) return PrototypeSurvival.PlaceCue.None;
            Vector3 eye = worldPosition + Vector3.up * 1.6f;
            Vector3 seat = ValleyCampsite.BenchSeatPoint(valleyTerrain) + Vector3.up * .3f;
            return Physics.Linecast(eye, seat, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                ? PrototypeSurvival.PlaceCue.None
                : PrototypeSurvival.PlaceCue.Nearby;
        }

        // Physically covered from rain: standing under the trailhead lean-to roof, or seated inside the camp tent.
        private bool IsCoveredFromRain(Vector3 worldPosition, bool seated)
        {
            if (trailheadShelter != null)
            {
                Vector3 local = trailheadShelter.InverseTransformPoint(worldPosition);
                if (Mathf.Abs(local.x) <= ShelterHalfWidth && local.z >= ShelterBackZ && local.z <= ShelterFrontZ
                    && local.y >= ShelterMinY && local.y <= ShelterMaxY)
                {
                    return true;
                }
            }
            if (seated && campRestEnabled && ValleyCampsite.IsInsideTent(worldPosition)) return true;
            return portableShelter != null && portableShelter.IsCovered(worldPosition);
        }

        private bool IsShelterSiteProtected(Vector3 center, float footprintMargin)
        {
            float corridor = trailCorridorHalfWidth + footprintMargin;
            return DistanceToPolylineXZ(center, resolvedDirectTrail) <= corridor
                || DistanceToPolylineXZ(center, resolvedGentleTrail) <= corridor
                || (creekGuide != null && DistanceToPolylineXZ(center, creekGuide.Trail) <= corridor)
                || HorizontalDistance(center, resolvedTrailhead) <= 8.5f + footprintMargin
                || HorizontalDistance(center, resolvedLookout) <= 8f + footprintMargin
                || (campRestEnabled && Vector2.Distance(new Vector2(center.x, center.z), ValleyCampsite.Site) <= 4f + footprintMargin);
        }

        private bool IsAtWaterSource(Vector3 worldPosition)
        {
            if (HorizontalDistance(worldPosition, resolvedTrailhead) <= TrailheadWaterRadius)
            {
                return true;
            }
            return IsCreekRefillZone(worldPosition);
        }

        private bool IsCreekRefillZone(Vector3 worldPosition) =>
            // Same source band and existing deck exclusions; the marked bank is a known example, not the only source.
            HorizontalDistance(worldPosition, resolvedTrailhead) > TrailheadWaterRadius
            && ValleyTrailLayout.HasCreek(worldPosition.z)
            && Mathf.Abs(worldPosition.x - CreekCenterX(worldPosition.z)) <= CreekWaterReach
            && !IsOnBuiltCreekDeck(worldPosition);

        private static bool HasDryCreekBankSupport(CharacterController hiker, TerrainCollider floor)
        {
            if (hiker == null || floor == null || !hiker.enabled || !hiker.isGrounded) return false;
            Vector3 sole = hiker.transform.position + Vector3.up * (hiker.center.y - hiker.height * .5f);
            if (!Physics.Raycast(sole + Vector3.up * .35f, Vector3.down, out RaycastHit hit, .71f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider != floor
                || hit.normal.y < .7071f || hit.point.y > sole.y + .12f) return false;
            return IsDryCreekBankPoint(hit.point);
        }

        // Historic banks may lie below the extrapolated water plane, but are dry OUTSIDE the rendered ribbon.
        private static bool IsDryCreekBankPoint(Vector3 point) =>
            !ValleyTrailLayout.IsInsideCreekRibbon(point.x, point.z) || point.y > CreekWaterY(point.z) + .025f;

        private Vector3 SnapToTerrain(Vector3 position)
        {
            if (valleyTerrain == null)
            {
                return position;
            }
            return new Vector3(position.x, SampleGroundHeight(position.x, position.z), position.z);
        }

        private Vector3[] ResolveTrailPoints(Transform[] waypoints, Vector3 fallbackStart, Vector3 fallbackEnd)
        {
            if (waypoints == null || waypoints.Length < 2)
            {
                return new[] { fallbackStart, fallbackEnd };
            }

            var points = new Vector3[waypoints.Length];
            for (int i = 0; i < waypoints.Length; i++)
            {
                points[i] = waypoints[i] != null ? SnapToTerrain(waypoints[i].position) : fallbackStart;
            }
            return points;
        }

        private static Vector3[] ExtractMiddleSection(Vector3[] trail)
        {
            if (trail.Length <= 3)
            {
                return trail;
            }

            // Exclude shared trailhead (0), junction (1), and lookout summit (last).
            int startIndex = 2;
            int endIndex = trail.Length - 2;
            if (endIndex <= startIndex)
            {
                startIndex = 1;
                endIndex = trail.Length - 1;
            }

            int count = endIndex - startIndex + 1;
            var section = new Vector3[count];
            Array.Copy(trail, startIndex, section, 0, count);
            return section;
        }

        private void ConfigureFieldMap(
            PrototypeFieldMap fieldMap,
            Vector3[] directTrail,
            Vector3[] gentleTrail,
            Vector3 junction)
        {
            float minX = float.PositiveInfinity;
            float maxX = float.NegativeInfinity;
            float minZ = float.PositiveInfinity;
            float maxZ = float.NegativeInfinity;
            ExpandBounds(directTrail, ref minX, ref maxX, ref minZ, ref maxZ);
            ExpandBounds(gentleTrail, ref minX, ref maxX, ref minZ, ref maxZ);

            // Include the creek channel east of the gentle trail so it anchors map orientation.
            for (float z = minZ; z <= maxZ; z += 4f)
            {
                if (ValleyTrailLayout.HasCreek(z)) maxX = Mathf.Max(maxX, CreekCenterX(z) + creekHalfWidth);
            }
            // And the whole tarn: the destination view.
            Vector2 tarn = ValleyTrailLayout.TarnCenter;
            float tarnReach = Mathf.Max(ValleyTrailLayout.TarnRadiusX, ValleyTrailLayout.TarnRadiusZ);
            minX = Mathf.Min(minX, tarn.x - tarnReach);
            maxX = Mathf.Max(maxX, tarn.x + tarnReach);
            maxZ = Mathf.Max(maxZ, tarn.y + ValleyTrailLayout.TarnRadiusZ + 8f);

            minX -= mapPadding;
            maxX += mapPadding;
            minZ -= mapPadding;
            maxZ += mapPadding;

            if (valleyTerrain != null && valleyTerrain.terrainData != null)
            {
                Vector3 origin = valleyTerrain.transform.position;
                Vector3 size = valleyTerrain.terrainData.size;
                minX = Mathf.Max(origin.x, minX);
                maxX = Mathf.Min(origin.x + size.x, maxX);
                minZ = Mathf.Max(origin.z, minZ);
                maxZ = Mathf.Min(origin.z + size.z, maxZ);
            }

            Rect bounds = Rect.MinMaxRect(minX, minZ, maxX, maxZ);
            float minHeight = float.PositiveInfinity;
            float maxHeight = float.NegativeInfinity;
            const int samples = 16;
            for (int iz = 0; iz <= samples; iz++)
            {
                float z = Mathf.Lerp(bounds.yMin, bounds.yMax, iz / (float)samples);
                for (int ix = 0; ix <= samples; ix++)
                {
                    float x = Mathf.Lerp(bounds.xMin, bounds.xMax, ix / (float)samples);
                    float h = SampleGroundHeight(x, z);
                    if (h < minHeight) minHeight = h;
                    if (h > maxHeight) maxHeight = h;
                }
            }

            if (float.IsInfinity(minHeight))
            {
                minHeight = 0f;
                maxHeight = 25f;
            }

            fieldMap.ConfigureMap(
                bounds,
                SampleGroundHeight,
                minHeight,
                maxHeight,
                contourStep: 5.0f,
                sampleWater: IsInCreekOrTarn,
                sampleDistance: 0.7f);
            fieldMap.SetTrails(directTrail, gentleTrail);
            fieldMap.SetJunction(junction);

            // The station remains at its real stock refill spot. The optional bank marker is published later,
            // only after bridge generation and physical validation of the marked dry access.
            fieldMap.AddWaterPoint(resolvedTrailhead);
        }

        private static Vector3 NearestPointXZ(Vector3 p, Vector3[] polyline)
        {
            Vector3 best = polyline[0];
            float bestDistance = float.PositiveInfinity;
            for (int i = 1; i < polyline.Length; i++)
            {
                Vector2 a = new(polyline[i - 1].x, polyline[i - 1].z), b = new(polyline[i].x, polyline[i].z);
                Vector2 ab = b - a;
                float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(new Vector2(p.x, p.z) - a, ab) / ab.sqrMagnitude) : 0f;
                Vector2 c = a + ab * t;
                float d = (new Vector2(p.x, p.z) - c).magnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = new Vector3(c.x, 0f, c.y);
                }
            }
            return best;
        }

        private bool IsInCreekOrTarn(float x, float z)
        {
            if (ValleyTrailLayout.TarnRadius01(x, z) < 1.2f && SampleGroundHeight(x, z) <= ValleyTrailLayout.TarnLevel + .05f)
            {
                return true;
            }
            if (!ValleyTrailLayout.HasCreek(z) || Mathf.Abs(x - CreekCenterX(z)) > creekHalfWidth)
            {
                return false;
            }
            return SampleGroundHeight(x, z) <= CreekWaterY(z) + 0.35f;
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static float DistanceToPolylineXZ(Vector3 position, Vector3[] points)
        {
            if (points == null || points.Length < 2)
            {
                return float.PositiveInfinity;
            }

            float bestSqr = float.PositiveInfinity;
            Vector2 p = new(position.x, position.z);
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 a = new(points[i - 1].x, points[i - 1].z);
                Vector2 b = new(points[i].x, points[i].z);
                Vector2 ab = b - a;
                float lenSqr = ab.sqrMagnitude;
                float t = lenSqr > 0.0001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSqr) : 0f;
                Vector2 closest = a + ab * t;
                float distSqr = (p - closest).sqrMagnitude;
                if (distSqr < bestSqr)
                {
                    bestSqr = distSqr;
                }
            }
            return Mathf.Sqrt(bestSqr);
        }

        private static void ExpandBounds(Vector3[] points, ref float minX, ref float maxX, ref float minZ, ref float maxZ)
        {
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = points[i];
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.z < minZ) minZ = p.z;
                if (p.z > maxZ) maxZ = p.z;
            }
        }

        private static void EnsureSunLight()
        {
            Light existingSun = RenderSettings.sun;
            if (existingSun != null)
            {
                return;
            }

            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (Light light in lights)
            {
                if (light.type == LightType.Directional)
                {
                    RenderSettings.sun = light;
                    return;
                }
            }

            var lightObject = new GameObject("Sun");
            lightObject.transform.rotation = Quaternion.Euler(46f, -32f, 0f);
            Light sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
        }

        private void OnDrawGizmos()
        {
            DrawTrailGizmo(directWaypoints, new Color(0.79f, 0.44f, 0.20f));
            DrawTrailGizmo(gentleWaypoints, new Color(0.27f, 0.68f, 0.92f));

            if (trailheadPoint != null)
            {
                Gizmos.color = Color.white;
                Gizmos.DrawWireSphere(trailheadPoint.position + Vector3.up * 0.25f, arrivalHalfExtent);
            }
            if (lookoutPoint != null)
            {
                Gizmos.color = new Color(1f, 0.79f, 0.25f);
                Gizmos.DrawWireSphere(lookoutPoint.position + Vector3.up * 0.25f, arrivalHalfExtent);
            }
        }

        private static void DrawTrailGizmo(Transform[] points, Color color)
        {
            if (points == null || points.Length < 2)
            {
                return;
            }

            Gizmos.color = color;
            for (int i = 1; i < points.Length; i++)
            {
                if (points[i - 1] != null && points[i] != null)
                {
                    Gizmos.DrawLine(
                        points[i - 1].position + Vector3.up * 0.3f,
                        points[i].position + Vector3.up * 0.3f);
                }
            }
        }
    }
}
