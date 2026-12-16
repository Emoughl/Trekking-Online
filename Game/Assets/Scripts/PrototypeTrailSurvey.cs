using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TrekkingOnline.Prototype
{
    // First optional local mission. Shares the hike save; its own receipt is the only authority for the local wage.
    [DefaultExecutionOrder(80)]
    public sealed class PrototypeTrailSurvey : MonoBehaviour
    {
        public enum SurveyStage { Available, Accepted, Surveying, Recorded, Reported }

        public readonly struct SurveyRecord
        {
            public string SignId { get; }
            public string Condition { get; }
            public double WorldSeconds { get; }
            public string ObserverId => "local-trekker";

            internal SurveyRecord(double worldSeconds)
            {
                SignId = JunctionSignId;
                Condition = "readable";
                WorldSeconds = worldSeconds;
            }
        }

        public const string MissionId = "VT-01";
        public const int ExpectedWage = 30; // Fictional units; a prototype tuning value, not real money.
        public const string JunctionSignId = "valley-junction-sign";
        public const string ContinueBlockedMessage = "Đang làm VT-01. Hãy báo việc hoặc hủy trước.";

        private const float StationRadius = 5f;
        private const float StationHeight = 2.5f;
        private const float SignRadius = 3.4f;
        private const float SignHeight = 2.25f;
        private const float MinFacing = .55f; // About 57°; works with both cameras.
        private const float SurveySeconds = 1.15f;

        private struct Sign
        {
            public Transform Transform;
            public string Caption;
        }

        private PrototypeWalker walker;
        private PrototypeOrbitCamera cameraRig;
        private PrototypeFieldMap map;
        private PrototypeSurvival survival;
        private PrototypeWorldClock clock;
        private PrototypeJournal journal;
        private PrototypeControls controls;
        private Vector3 station;
        private Sign[] signposts;
        private Transform junctionSign;
        private ActiveTripStore store;
        private string instanceId;
        private ActiveTripStore.SurveyReceipt? result;
        private bool briefOpen;
        private float surveyTime;

        public SurveyStage Stage { get; private set; }
        public SurveyRecord? Record { get; private set; }
        public int RecordedCount { get; private set; }
        public int ReportCount { get; private set; }
        public string LastNotice { get; private set; }
        public string ContextHint { get; private set; }
        public string ProgressHint { get; private set; }
        public bool IsActive => Stage == SurveyStage.Accepted || Stage == SurveyStage.Surveying || Stage == SurveyStage.Recorded;

        internal readonly struct RestorePlan
        {
            public readonly SurveyStage Stage;
            public readonly string InstanceId;
            public readonly SurveyRecord? Evidence;
            public readonly ActiveTripStore.SurveyReceipt? Receipt;
            public bool IsPending => Stage == SurveyStage.Accepted || Stage == SurveyStage.Recorded;
            public RestorePlan(SurveyStage stage, string id = null, SurveyRecord? evidence = null,
                ActiveTripStore.SurveyReceipt? receipt = null)
            {
                Stage = stage;
                InstanceId = id;
                Evidence = evidence;
                Receipt = receipt;
            }
        }

        internal void SetStore(ActiveTripStore tripStore)
        {
            store = tripStore;
            if (RefreshProfileReceipt(out var paid) && paid.HasValue)
                ApplyRestore(ReportedPlan(paid.Value));
        }

        private bool RefreshProfileReceipt(out ActiveTripStore.SurveyReceipt? paid)
        {
            paid = null;
            bool readable = store != null && store.TryReadSurveyWage(out paid);
            journal.SetSurveyReceipt(readable, paid);
            return readable;
        }

        private static RestorePlan ReportedPlan(ActiveTripStore.SurveyReceipt receipt) => new(
            SurveyStage.Reported, receipt.InstanceId, new SurveyRecord(receipt.ObservedSeconds), receipt);

        internal void CaptureInto(ActiveTripSnapshot trip)
        {
            trip.surveyStage = Stage switch
            {
                SurveyStage.Accepted or SurveyStage.Surveying => TripSurveyStage.Accepted,
                SurveyStage.Recorded => TripSurveyStage.Recorded,
                SurveyStage.Reported => TripSurveyStage.Reported,
                _ => TripSurveyStage.None
            };
            if (trip.surveyStage == TripSurveyStage.None) return;
            trip.surveyMissionId = MissionId;
            trip.surveyInstanceId = instanceId;
            if (Record is SurveyRecord record)
            {
                trip.surveySignId = record.SignId;
                trip.surveyCondition = record.Condition;
                trip.surveyObserverId = record.ObserverId;
                trip.surveyObservedSeconds = record.WorldSeconds;
            }
        }

        internal bool TryPrepareRestore(ActiveTripSnapshot trip, out RestorePlan plan)
        {
            plan = default;
            ActiveTripStore.SurveyReceipt? paid = null;
            bool readable = store != null && store.TryReadSurveyWage(out paid);
            if (trip.surveyStage == TripSurveyStage.None)
            {
                // A broken optional job ledger must not prevent a free explorer from continuing the hike.
                plan = paid.HasValue ? ReportedPlan(paid.Value) : new RestorePlan(SurveyStage.Available);
                return true;
            }
            if (!readable || !store.TryReadLegacySurveyReport(trip.surveyInstanceId, out var historical)) return false;
            if ((historical ?? paid) is ActiveTripStore.SurveyReceipt receipt)
            {
                // Never resurrect a stale pending snapshot. For a reported snapshot the receipt must match;
                // for an older pending snapshot another already-settled job is a valid read-only outcome.
                bool same = receipt.InstanceId == trip.surveyInstanceId;
                if ((!same && trip.surveyStage == TripSurveyStage.Reported)
                    || (same && trip.surveyStage != TripSurveyStage.Accepted && trip.surveyObservedSeconds != receipt.ObservedSeconds))
                    return false;
                plan = ReportedPlan(receipt);
                return true;
            }
            if (trip.surveyStage == TripSurveyStage.Reported || junctionSign == null) return false;
            plan = trip.surveyStage == TripSurveyStage.Recorded
                ? new RestorePlan(SurveyStage.Recorded, trip.surveyInstanceId, new SurveyRecord(trip.surveyObservedSeconds))
                : new RestorePlan(SurveyStage.Accepted, trip.surveyInstanceId);
            return true;
        }

        // Only called after all route/scene/quest checks. No reporting, notice, storage write or progression event.
        internal void ApplyRestore(RestorePlan plan)
        {
            Stage = plan.Stage;
            instanceId = plan.InstanceId;
            Record = plan.Evidence;
            result = plan.Receipt;
            if (result.HasValue) journal.SetSurveyReceipt(true, result);
            briefOpen = false;
            surveyTime = 0f;
            ContextHint = null;
            ProgressHint = null;
            RefreshMapTarget();
        }

        internal void Initialize(PrototypeWalker player, PrototypeOrbitCamera camera, PrototypeFieldMap fieldMap,
            PrototypeSurvival body, PrototypeWorldClock worldClock, PrototypeJournal log, PrototypeControls input,
            Vector3 trailhead, Transform signs)
        {
            walker = player;
            cameraRig = camera;
            map = fieldMap;
            survival = body;
            clock = worldClock;
            journal = log;
            controls = input;
            station = trailhead;
            junctionSign = signs != null ? signs.Find("Junction Signpost") : null;
            signposts = new[]
            {
                new Sign { Transform = junctionSign, Caption = "Biển ngã rẽ: hai lối đều dẫn đến đài." },
                Other("Direct Ridge Signpost", "Biển sườn đá: theo lối dốc đến đài."),
                Other("Gentle Creek Signpost", "Biển ven suối: đi theo lối thoải."),
                Other("Gentle Shoulder Signpost", "Biển vai núi: theo lối thoải lên đài."),
                Other("Lookout Return Signpost", "Biển đài ngắm: hai lối về trạm.")
            };
            walker.Respawned += ResetActiveSurvey;

            Sign Other(string path, string caption) =>
                new() { Transform = signs != null ? signs.Find(path) : null, Caption = caption };
        }

        private void LateUpdate()
        {
            if (walker == null) return;
            ContextHint = null;
            ProgressHint = null;
            bool canInteract = !PrototypeHud.NormalHudSuppressed && !map.IsOpen && !survival.IsConditionPanelOpen
                && !journal.IsOpen && !controls.IsHudPanelOpen;
            if (!canInteract)
            {
                briefOpen = false;
                if (Stage == SurveyStage.Surveying) InterruptSurvey();
                return;
            }

            var keyboard = Keyboard.current;
            bool atStation = IsWithin(walker.transform.position, station, StationRadius, StationHeight);
            var sign = FindReadableSign();
            if (!atStation || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)) briefOpen = false;

            if (Stage == SurveyStage.Surveying)
            {
                if (junctionSign == null || sign.Transform != junctionSign)
                {
                    InterruptSurvey();
                }
                else
                {
                    surveyTime += Mathf.Min(Time.unscaledDeltaTime, .10f);
                    if (surveyTime >= SurveySeconds)
                    {
                        Record = new SurveyRecord(clock.Clock.TotalWorldSeconds);
                        RecordedCount++;
                        Stage = SurveyStage.Recorded;
                        RefreshMapTarget();
                        Notice("VT-01: đã đọc biển. Về trạm báo việc.");
                    }
                }
            }
            else if (keyboard != null && keyboard.f6Key.wasPressedThisFrame && walker.IsGrounded)
            {
                if (atStation)
                {
                    bool cancel = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                    InteractAtStation(cancel);
                }
                else if (sign.Transform != null)
                {
                    if (Stage == SurveyStage.Accepted && sign.Transform == junctionSign && junctionSign != null)
                    {
                        Stage = SurveyStage.Surveying;
                        surveyTime = 0f;
                    }
                    else Notice(sign.Caption); // Even a free explorer can read any sign without earning quest credit.
                }
            }

            if (atStation && (junctionSign != null || Stage == SurveyStage.Reported))
            {
                ContextHint = Stage switch
                {
                    SurveyStage.Available => briefOpen ? $"VT-01: Đọc biển ngã rẽ, báo về trạm · Công {ExpectedWage} · F6 nhận"
                        : "F6 · Xem việc VT-01 (tùy chọn)",
                    SurveyStage.Accepted => "VT-01 còn thiếu biển · Shift+F6 hủy",
                    SurveyStage.Recorded => "F6 · Báo kết quả VT-01 tại trạm",
                    SurveyStage.Reported => "F6 · Xem kết quả đã báo",
                    _ => null
                };
            }
            else if (sign.Transform != null)
            {
                ContextHint = Stage == SurveyStage.Surveying ? "VT-01 · Đang đọc, giữ hướng nhìn"
                    : Stage == SurveyStage.Accepted && sign.Transform == junctionSign ? "F6 · Khảo sát biển VT-01" : "F6 · Đọc biển chỉ đường";
            }
            // An untracked guide (M map VT-01 row) drops only this progress line; the job, F6 and its hints stay.
            ProgressHint = !map.SurveyGuideTracked ? null : Stage switch
            {
                SurveyStage.Accepted => "VT-01 · Tìm biển ngã rẽ trên bản đồ (M)",
                SurveyStage.Recorded => "VT-01 · Về trạm báo kết quả (M)",
                _ => null
            };
        }

        private void InteractAtStation(bool cancel)
        {
            if (Stage == SurveyStage.Reported)
            {
                if (!cancel && result.HasValue) ShowResult(result.Value, newlyPaid: false);
                return;
            }
            if (junctionSign == null) return; // Never start a quest with no working objective in the scene.
            if (cancel)
            {
                if (IsActive)
                {
                    ResetActiveSurvey();
                    Notice("Đã hủy VT-01; có thể nhận lại ở trạm.");
                }
                else briefOpen = false;
                return;
            }
            switch (Stage)
            {
                case SurveyStage.Available:
                    if (!RefreshProfileReceipt(out var paid))
                    {
                        briefOpen = false;
                        Notice("Chưa đọc được biên nhận VT-01; chưa nhận việc.");
                        break;
                    }
                    if (paid.HasValue)
                    {
                        ApplyRestore(ReportedPlan(paid.Value));
                        ShowResult(paid.Value, newlyPaid: false);
                        break;
                    }
                    if (!briefOpen)
                    {
                        briefOpen = true;
                        break;
                    }
                    briefOpen = false;
                    instanceId = Guid.NewGuid().ToString("N");
                    Stage = SurveyStage.Accepted;
                    RefreshMapTarget();
                    Notice("Đã nhận VT-01. Tìm biển ngã rẽ (M).");
                    break;
                case SurveyStage.Accepted:
                    Notice("VT-01 chưa xong: còn thiếu biển ngã rẽ.");
                    break;
                case SurveyStage.Recorded:
                    if (store == null || !Record.HasValue
                        || !store.TryPublishSurveyWage(instanceId, Record.Value, out var receipt, out bool published))
                    {
                        RefreshProfileReceipt(out _);
                        Notice("Chưa ghi được tiền công VT-01; hãy thử lại.");
                        break;
                    }
                    ApplyRestore(ReportedPlan(receipt));
                    if (published) ReportCount++;
                    ShowResult(receipt, published);
                    break;
            }
        }

        private void ShowResult(ActiveTripStore.SurveyReceipt receipt, bool newlyPaid)
        {
            if (receipt.Wage == 0) Notice("VT-01 đã báo: biển đọc được. Bản cũ, không tiền công.");
            else if (newlyPaid) Notice($"VT-01: biển đọc được · +{receipt.Wage} tiền công · J");
            else Notice($"VT-01 đã báo: biển đọc được · Công {receipt.Wage} · J");
        }

        private Sign FindReadableSign()
        {
            Vector3 p = walker.transform.position;
            if (!walker.IsGrounded) return default;
            float nearest = float.PositiveInfinity;
            Sign best = default;
            foreach (Sign sign in signposts)
            {
                if (sign.Transform == null || !IsWithin(p, sign.Transform.position, SignRadius, SignHeight)) continue;
                Vector3 board = sign.Transform.position + Vector3.up * 1.5f;
                Vector3 eye = p + Vector3.up * 1.55f;
                Vector3 to = board - eye;
                float d2 = to.sqrMagnitude;
                if (d2 >= nearest || Vector3.Dot(cameraRig.transform.forward, to.normalized) < MinFacing) continue;
                if (Physics.Linecast(eye, board, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(sign.Transform)) continue;

                best = sign;
                nearest = d2;
            }
            return best;
        }

        private static bool IsWithin(Vector3 position, Vector3 anchor, float radius, float height)
        {
            Vector3 diff = position - anchor;
            return Mathf.Abs(diff.y) <= height && diff.x * diff.x + diff.z * diff.z <= radius * radius;
        }

        private void RefreshMapTarget() => map.SetSurveyObjective(Stage switch
        {
            SurveyStage.Accepted or SurveyStage.Surveying when junctionSign != null => junctionSign.position,
            SurveyStage.Recorded => station,
            _ => (Vector3?)null
        }, instanceId);

        private void InterruptSurvey()
        {
            Stage = SurveyStage.Accepted;
            surveyTime = 0f;
            Notice("Chưa đọc xong biển VT-01.");
        }

        private void ResetActiveSurvey()
        {
            briefOpen = false;
            if (!IsActive) return; // An already reported result remains view-only after R in this session.
            Stage = SurveyStage.Available;
            surveyTime = 0f;
            Record = null;
            instanceId = null;
            RefreshMapTarget();
            Notice("Đã đặt lại việc VT-01.");
        }

        private void Notice(string text)
        {
            LastNotice = text;
            survival.ShowHudNotice(text);
        }

        private void OnDestroy()
        {
            if (walker != null) walker.Respawned -= ResetActiveSurvey;
        }
    }
}
