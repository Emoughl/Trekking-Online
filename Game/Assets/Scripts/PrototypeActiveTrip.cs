using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrekkingOnline.Prototype
{
    // Manual ValleyTrail prototype. Runs after the route, clock and survival step, so F5 captures and F9 applies a
    // coherent frame. Continue never emits a respawn/completion signal and never changes the physical HUD preferences.
    [DefaultExecutionOrder(100)]
    public sealed class PrototypeActiveTrip : MonoBehaviour
    {
        public const string ShortcutHint = "F5 Lưu chuyến · F9 Tiếp tục";
        public static string StorageRootOverride;

        private const float SearchRadius = 4f;
        private const float VerticalSearch = 3f;
        private const float MaxExactHeightDifference = .16f;
        private const float SpawnClearance = .10f;

        private PrototypeWalker walker;
        private CharacterController controller;
        private PrototypeRoute route;
        private PrototypeSurvival survival;
        private PrototypeWorldClock clock;
        private PrototypeOrbitCamera cameraRig;
        private PrototypeFieldMap map;
        private PrototypeJournal journal;
        private Terrain terrain;
        private ActiveTripStore store;
        private PrototypeTrailSurvey survey;
        private PrototypeValleyWeather weather;
        // Optional: scenes without weather save the block as absent and restore nothing.
        internal void SetWeather(PrototypeValleyWeather valleyWeather) => weather = valleyWeather;
        internal void SetTrailSurvey(PrototypeTrailSurvey quest)
        {
            survey = quest;
            survey.SetStore(store);
        }
        private PrototypeControls controls;
        private bool startupChecked;
        private string offeredTripId;
        private string savedTripId;
        private double nextCompletionAttempt;
        private static readonly Vector2[] SearchDirs =
        {
            Vector2.right, Vector2.up, Vector2.left, Vector2.down,
            new(.7071068f,.7071068f), new(-.7071068f,.7071068f),
            new(-.7071068f,-.7071068f), new(.7071068f,-.7071068f)
        };

        public int SaveCount { get; private set; }
        public int ContinueCount { get; private set; }
        public int SurveyRecoveryCount { get; private set; }
        public string LastNotice { get; private set; }
        public string StorageFilePath => store?.FilePath;

        internal void Initialize(PrototypeWalker player, PrototypeRoute journey, PrototypeSurvival body,
            PrototypeWorldClock worldClock, PrototypeOrbitCamera camera, PrototypeFieldMap fieldMap,
            PrototypeJournal expeditionJournal, Terrain ground)
        {
            controls = GetComponent<PrototypeControls>();
            walker = player;
            controller = player.GetComponent<CharacterController>();
            route = journey;
            survival = body;
            clock = worldClock;
            cameraRig = camera;
            map = fieldMap;
            journal = expeditionJournal;
            terrain = ground;
            string root = string.IsNullOrEmpty(StorageRootOverride) ? Application.persistentDataPath : StorageRootOverride;
            store = new ActiveTripStore(root);
            walker.Respawned += ClearSavedTripBinding;
            route.ConfigureCompletionGate(TryPublishCompletion);
        }

        private bool StationReady => walker.IsGrounded && walker.AirborneSeconds == 0f
            && walker.CurrentSpeed >= 0f && walker.CurrentSpeed <= .15f && !walker.IsCrouched
            && !walker.IsWetRockSkidding && !walker.SurfaceSwimBlocksGroundActions && !survival.IsResting;

        internal bool HasStationOffer => offeredTripId != null && route.CanContinueFromStation
            && survey?.IsActive != true && StationReady;

        private void DismissStationOffer()
        {
            startupChecked = true;
            offeredTripId = null;
        }

        private void LateUpdate()
        {
            if (store == null) return;
            // Departure ends the opportunity even behind an overlay or without a keyboard.
            if ((!startupChecked || offeredTripId != null) && (!route.CanContinueFromStation || survey?.IsActive == true))
                DismissStationOffer();
            if (PrototypeHud.NormalHudSuppressed) return;
            Keyboard keyboard = Keyboard.current;
            bool save = keyboard != null && keyboard.f5Key.wasPressedThisFrame;
            bool load = keyboard != null && keyboard.f9Key.wasPressedThisFrame;
            if (save && load) return;
            // First slice: the snapshot has no stance, so never capture or apply one around a crouched capsule.
            if ((save || load) && walker.IsCrouched)
            {
                Notice("Hãy đứng dậy trước.");
                return;
            }
            if (save && (walker.SurfaceSwimBlocksGroundActions || walker.UnsafeSurfaceSwimSnapshot(walker.transform.position)))
            {
                Notice("Lên chỗ cạn rồi lưu chuyến.");
                return;
            }
            if (save) SaveTrip();
            else if (load)
            {
                DismissStationOffer();
                ContinueTrip();
            }
            else if (!startupChecked && controls != null && survey != null && weather != null && StationReady)
            {
                // One silent probe after ValleyTrail has wired the scene and the player has settled.
                // Retain only an identity to reject a swapped slot, never a plan to apply later.
                startupChecked = true;
                if (PrepareContinue(out var plan) == null && plan.CanOffer)
                    offeredTripId = plan.Read.Snapshot.tripId;
            }
            else if (offeredTripId != null && controls != null && controls.TryGetStationChoice(out bool resume))
            {
                string id = offeredTripId;
                DismissStationOffer();
                if (resume) ContinueTrip(id);
            }
        }

        private void Notice(string text)
        {
            LastNotice = text;
            survival.ShowHudNotice(text);
        }

        private void SaveTrip()
        {
            if (!route.HasActiveTrip)
            {
                Notice("Chưa có chuyến đang đi để lưu.");
                return;
            }
            // A wall or step can stop displacement before the short skid state has actually settled.
            if (!walker.IsGrounded || walker.CurrentSpeed > .15f || walker.IsWetRockSkidding)
            {
                Notice("Hãy đứng yên trên mặt đất để lưu.");
                return;
            }
            if (journal.StoreState == ExpeditionJournalStore.LoadState.Unreadable)
            {
                Notice("Không đọc được nhật ký, chưa lưu chuyến.");
                return;
            }

            Vector3 position = walker.transform.position;
            var trip = new ActiveTripSnapshot
            {
                tripId = savedTripId ?? Guid.NewGuid().ToString("N"),
                sceneId = ActiveTripSnapshot.ValleySceneId,
                routeId = ActiveTripSnapshot.ValleyLoopId,
                playerX = position.x, playerY = position.y, playerZ = position.z,
                playerYaw = FullCircle(walker.VisualYaw),
                cameraView = cameraRig.IsFirstPerson ? TripCameraView.FirstPerson : TripCameraView.ThirdPerson,
                cameraYaw = FullCircle(cameraRig.Yaw), cameraPitch = cameraRig.Pitch,
                worldSeconds = clock.Clock.TotalWorldSeconds, worldClockRate = clock.Clock.Rate,
                activity = survival.IsResting ? TripActivity.Resting : TripActivity.OnFoot,
                stamina = survival.Stamina, fatigue = survival.Fatigue, hydration = survival.Hydration,
                waterBottleItemId = WaterBottleState.ItemId, remainingWaterSips = survival.WaterBottle.RemainingSips,
                hasTrailRation = survival.TrailRationsRemaining == 1,
                trailEnergyCenti = survival.TrailEnergyCenti
            };
            route.CaptureProgress(trip);
            trip.surveyStage = TripSurveyStage.None;
            survey?.CaptureInto(trip);
            if (weather != null) trip.SetWeather(weather.Capture());
            if (!ActiveTripSnapshot.IsValid(trip) || !trip.HasValidSurvey()
                || (trip.WeatherKind != ActiveTripWeather.Kind.Absent && trip.WeatherKind != ActiveTripWeather.Kind.Valid)
                || !TryResolveStandingPoint(trip, out _, out _))
            {
                Notice("Vị trí này chưa an toàn để lưu chuyến.");
                return;
            }
            ActiveTripStore.WriteState result = store.Save(trip);
            if (result == ActiveTripStore.WriteState.Saved)
            {
                savedTripId = trip.tripId;
                SaveCount++;
                Notice(survey?.Stage == PrototypeTrailSurvey.SurveyStage.Surveying
                    ? "Đã lưu. Khi mở lại, đọc lại biển từ đầu."
                    : "Đã lưu chuyến. F9 để tiếp tục từ trạm.");
            }
            else
            {
                Notice(result == ActiveTripStore.WriteState.ExistingDataNeedsReview
                    ? "Bản lưu cũ cần kiểm tra; không ghi đè."
                    : "Chưa lưu được chuyến; hãy thử lại.");
            }
        }

        private struct ContinuePlan
        {
            public ActiveTripStore.ReadResult Read;
            public PrototypeTrailSurvey.RestorePlan Mission;
            public bool Finished;
            public Vector3 Stand;
            public bool Relocated;

            // Only explicit F9 may recover a backup, a legacy file or a retired mission.
            public bool CanOffer => !Finished && Read.State == ActiveTripStore.ReadState.Loaded
                && Read.DetectedVersion == ActiveTripStore.SchemaVersion;
        }

        // Null means a complete plan. No notices, gameplay setters or writes during the startup probe.
        private string PrepareContinue(out ContinuePlan plan)
        {
            plan = default;
            if (survey != null && survey.IsActive)
            {
                return PrototypeTrailSurvey.ContinueBlockedMessage;
            }
            if (!route.CanContinueFromStation || !walker.IsGrounded || walker.CurrentSpeed > .15f)
            {
                return "Chỉ tiếp tục chuyến đã lưu khi còn ở trạm.";
            }
            var read = store.Load();
            if (read.State != ActiveTripStore.ReadState.Loaded && read.State != ActiveTripStore.ReadState.RecoveredFromBackup)
            {
                return read.State switch
                {
                    ActiveTripStore.ReadState.Missing => "Chưa có chuyến đã lưu.",
                    ActiveTripStore.ReadState.UnsupportedVersion => $"Bản lưu v{read.DetectedVersion} không tương thích.",
                    ActiveTripStore.ReadState.Corrupt => "Bản lưu hỏng; đã giữ nguyên tệp.",
                    _ => "Không đọc được bản lưu."
                };
            }

            ActiveTripSnapshot trip = read.Snapshot;
            if (!ActiveTripSnapshot.IsTripId(trip.tripId) || journal.StoreState == ExpeditionJournalStore.LoadState.Unreadable
                || !store.TryReadRetirement(trip.tripId, out bool retired))
            {
                return "Không xác minh được chuyến đã lưu.";
            }
            var mission = default(PrototypeTrailSurvey.RestorePlan);
            if ((survey == null && trip.surveyStage != TripSurveyStage.None)
                || (survey != null && !survey.TryPrepareRestore(trip, out mission)))
            {
                return "Không xác minh được tiến độ VT-01.";
            }
            // The store already refused malformed or newer weather; re-checked here before anything is applied.
            ActiveTripWeather.Kind weatherKind = trip.WeatherKind;
            if (weatherKind != ActiveTripWeather.Kind.Absent
                && (weatherKind != ActiveTripWeather.Kind.Valid || !ValleyRainModel.IsValid(trip.WeatherSnapshot)))
            {
                return "Không xác minh được thời tiết đã lưu.";
            }
            plan.Read = read;
            plan.Mission = mission;
            plan.Finished = retired || journal.Entry?.tripId == trip.tripId;
            if (plan.Finished) return null;
            // Recorded weather with nowhere to apply it: refuse the live restore, still before any mutation. The finished
            // trip branch above stays available (it never reads or writes weather).
            if (weatherKind == ActiveTripWeather.Kind.Valid && weather == null)
            {
                return "Không xác minh được thời tiết đã lưu.";
            }
            if (walker.UnsafeSurfaceSwimSnapshot(trip.WorldPosition))
            {
                return "Bản lưu ở nước sâu; giữ nguyên tệp.";
            }
            if (!TryResolveStandingPoint(trip, out plan.Stand, out plan.Relocated))
            {
                return "Không tìm được chỗ đứng an toàn gần điểm lưu.";
            }

            return null;
        }

        private void ContinueTrip(string offeredId = null)
        {
            string problem = PrepareContinue(out var plan);
            if (problem != null)
            {
                Notice(problem);
                return;
            }
            var read = plan.Read;
            var trip = read.Snapshot;
            if (offeredId != null && (!plan.CanOffer || trip.tripId != offeredId))
            {
                Notice("Bản lưu đã thay đổi. Nhấn F9 để kiểm tra lại.");
                return;
            }
            var mission = plan.Mission;
            if (plan.Finished)
            {
                // Weather belongs to the retired hike: never applied from this branch.
                // A hike can finish at the station before F6 reports VT-01. Recover just that still-pending
                // mission at the station; never resurrect the retired route, body, clock or position.
                if (survey != null && mission.IsPending)
                {
                    survey.ApplyRestore(mission);
                    SurveyRecoveryCount++;
                    Notice("Chuyến đã xong. Chỉ tiếp tục VT-01 ở trạm.");
                }
                else if (survey != null && mission.Receipt.HasValue)
                {
                    // A retired hike can expose a verified old report without restoring any hike state.
                    survey.ApplyRestore(mission);
                    Notice("Chuyến đã xong. Xem biên nhận VT-01 ở J.");
                }
                else
                {
                    Notice("Chuyến này đã hoàn tất; không tiếp tục lại.");
                }
                return;
            }

            Vector3 stand = plan.Stand;
            // Preflight above is read-only. All setters below apply an already-validated plan synchronously. Do not call
            // R, emit Journal events, restore an overlay, or run the normal checkpoint/teleport accounting.
            walker.ApplyRestoredPose(stand, trip.playerYaw);
            route.ApplyRestoredProgress(trip, stand);
            survival.ApplyRestoredCondition(trip);
            clock.Clock.ApplyValidatedRestore(trip.worldSeconds, trip.worldClockRate);
            // After the clock: the weather re-anchors to the restored time, so the jump is not counted as rain or drying.
            if (weather != null)
            {
                if (trip.WeatherKind == ActiveTripWeather.Kind.Valid) weather.TryRestore(trip.WeatherSnapshot);
                else weather.RestoreUnknownHistory();
            }
            map.ResetTrace(); // no drawn line from the station to the saved point; trail history itself isn't serialized.
            cameraRig.RestoreView(trip.cameraView == TripCameraView.FirstPerson, trip.cameraYaw, trip.cameraPitch);
            survey?.ApplyRestore(mission);
            savedTripId = trip.tripId;
            ContinueCount++;
            string text = read.State == ActiveTripStore.ReadState.RecoveredFromBackup ? "Đã mở bản sao lưu." : "Đã tiếp tục chuyến.";
            if (plan.Relocated) text = "Đã chuyển tới chỗ đứng an toàn gần điểm lưu.";
            Notice(text);
        }

        private bool TryResolveStandingPoint(ActiveTripSnapshot trip, out Vector3 resolved, out bool relocated)
        {
            resolved = default;
            relocated = false;
            if (terrain == null || terrain.terrainData == null || controller == null) return false;
            Physics.SyncTransforms();
            Vector3 origin = trip.WorldPosition;
            if (TryStandingAt(origin, origin, trip, requireDryCreekShelf: false, out resolved))
            {
                relocated = (resolved - origin).sqrMagnitude > MaxExactHeightDifference * MaxExactHeightDifference;
                return true;
            }
            // If the original creek point lacked safe support, a nearby XZ just past the ribbon edge can
            // still overhang the cut channel. Require an above-water shelf only in this creek recovery search.
            bool requireDryCreekShelf = ValleyTrailLayout.IsInsideCreekRibbon(origin.x, origin.z);

            // At most 4 m laterally and 3 m vertically; prefer the original point, then nearby rings. Never turn a
            // load into progress by placing the hiker in the next checkpoint/return trigger.
            for (float r = .5f; r <= SearchRadius; r += .5f)
            {
                foreach (Vector2 d in SearchDirs)
                {
                    if (TryStandingAt(origin + new Vector3(d.x * r, 0f, d.y * r), origin, trip, requireDryCreekShelf, out resolved))
                    {
                        relocated = true;
                        return true;
                    }
                }
            }
            return false;
        }

        private bool TryStandingAt(Vector3 sampled, Vector3 saved, ActiveTripSnapshot trip,
            bool requireDryCreekShelf, out Vector3 stand)
        {
            stand = default;
            Vector3 origin = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            if (sampled.x < origin.x || sampled.x > origin.x + size.x
                || sampled.z < origin.z || sampled.z > origin.z + size.z) return false;

            float feetOffset = controller.center.y - controller.height * .5f;
            Vector3 ray = sampled + Vector3.up * (VerticalSearch + feetOffset);
            const int mask = Physics.DefaultRaycastLayers;
            if (!Physics.Raycast(ray, Vector3.down, out RaycastHit hit, VerticalSearch * 2f, mask, QueryTriggerInteraction.Ignore)
                || Vector3.Dot(Vector3.up, hit.normal) < Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad)
                // Never restore onto the ValleyTrail deadfall (trunk, stones): the existing ring search relocates instead.
                || hit.collider.GetComponentInParent<ValleyDeadfallArt>() != null) return false;

            // A solid creek-bed ray is not necessarily a safe footing. Check the actual support before either
            // exact-pose acceptance or nearby relocation; a built bridge still supplies an above-water hit.
            if (walker.UnsafeSurfaceSwimSnapshot(hit.point)
                || ValleyTrailLayout.IsSubmergedCreekSupport(hit.point)
                || (requireDryCreekShelf && ValleyTrailLayout.IsBelowCreekRecoveryShelf(hit.point))) return false;

            Vector3 floorPose = hit.point + Vector3.up * (SpawnClearance - feetOffset);
            bool originalXZ = sampled.x == saved.x && sampled.z == saved.z;
            if (originalXZ && Mathf.Abs(floorPose.y - saved.y) <= MaxExactHeightDifference && Fits(saved))
            {
                stand = saved;
                return true;
            }
            if (Mathf.Abs(floorPose.y - saved.y) > VerticalSearch || !Fits(floorPose)) return false;
            stand = floorPose;
            return true;

            bool Fits(Vector3 p)
            {
                if (route.WouldRestoreIntoNextCheckpoint(trip.checkpointsCompleted, p)) return false;
                Vector3 center = p + controller.center;
                float segment = Mathf.Max(0f, controller.height * .5f - controller.radius);
                float r = Mathf.Max(.05f, controller.radius - controller.skinWidth - .02f);
                return !Physics.CheckCapsule(center - Vector3.up * segment, center + Vector3.up * segment,
                    r, mask, QueryTriggerInteraction.Ignore);
            }
        }

        private bool TryPublishCompletion(double elapsedSeconds)
        {
            if (Time.unscaledTimeAsDouble < nextCompletionAttempt) return false;
            // For a saved trip, the journal publishes the ID and the result in the same atomic write, before the
            // route event. The marker is only a durable retention fallback when the journal moves on to another hike.
            bool ok = savedTripId == null
                ? journal.ProtectLatestTripReceipt(store.TryRetireCompletedTrip)
                : journal.TryCommitSavedTrip(savedTripId, elapsedSeconds, store.TryRetireCompletedTrip);
            if (!ok)
            {
                nextCompletionAttempt = Time.unscaledTimeAsDouble + 1d;
                Notice("Chưa ghi được nhật ký; sẽ thử lại khi ở trạm.");
            }
            return ok;
        }

        private void ClearSavedTripBinding()
        {
            DismissStationOffer();
            savedTripId = null;
            nextCompletionAttempt = 0d;
        }

        private static float FullCircle(float yaw)
        {
            float wrapped = Mathf.Repeat(yaw, 360f);
            return wrapped >= 360f ? 0f : wrapped;
        }

        private void OnDestroy()
        {
            if (walker != null) walker.Respawned -= ClearSavedTripBinding;
        }
    }
}
