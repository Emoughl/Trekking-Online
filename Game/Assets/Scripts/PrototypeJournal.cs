using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TrekkingOnline.Prototype
{
    // J shows the latest legitimate ValleyTrail round trip and the separate VT-01 completion receipt.
    public sealed class PrototypeJournal : MonoBehaviour
    {
        // Test harnesses point this at a sandbox folder before the scene loads. Null means Application.persistentDataPath.
        public static string StorageRootOverride;

        private PrototypeRoute route;
        private PrototypeFieldMap fieldMap;
        private PrototypeSurvival survival;
        private ExpeditionJournalStore store;
        // Optional read-only display history. Never consulted by completion, F9, retirement or rewards (they use Entry).
        private ExpeditionJournalHistory history;
        private PrototypeControls controls;
        private int historyPage; // 0 = the authoritative latest receipt (default); k = k-th most recent earlier trip
        private Rect olderRect, newerRect;
        private ExpeditionJournalHistory.ArchiveResult? lastArchiveResult;
        // What the last repaint that drew the history buttons was laid out for. A click counts only while all of it
        // still holds; any close, reopen, page, history, screen, HUD-scale or panel-position change makes it inert.
        private struct NavPaint
        {
            public int OpenEpoch, Page, Count, Width, Height;
            public float Scale, Top;
        }
        private NavPaint navPaint;
        private int openEpoch;
        private int recordedCompletion;
        private int committedBeforeEvent = -1;
        private ActiveTripStore.SurveyReceipt? surveyReceipt;
        private bool surveyReceiptReadable = true;

        private Keyboard activeKeyboard;
        private string keyboardLayout;
        private KeyControl toggleKey;

        private GUIStyle titleStyle;
        private GUIStyle closeStyle;
        private GUIStyle subtitleStyle;
        private GUIStyle labelStyle;
        private GUIStyle valueStyle;
        private GUIStyle doneStyle;
        private GUIStyle noteStyle;
        private GUIStyle emptyStyle;
        private int cachedScaleKey;

        public bool IsOpen { get; private set; }
        public Rect PanelRect { get; private set; }
        public bool LastTextClipped { get; private set; }
        public bool HasToggleKey => toggleKey != null;
        public ExpeditionJournalStore.LoadState StoreState => store != null ? store.State : ExpeditionJournalStore.LoadState.Empty;
        public ExpeditionJournalEntry Entry => store?.Entry;
        public string StorageFilePath => store?.FilePath;
        public int SaveCount { get; private set; }
        public int RejectedCompletionCount { get; private set; }
        public string LastSaveError { get; private set; }
        public ExpeditionJournalHistory.LoadState HistoryState => history != null ? history.State : ExpeditionJournalHistory.LoadState.Empty;
        internal int HistoryPage => historyPage;
        public bool SurveyReceiptReadable => surveyReceiptReadable;
        public bool SurveyCompleted => surveyReceiptReadable && surveyReceipt.HasValue;
        // Null means unreadable, not a zero balance. Only a validated immutable receipt yields credit.
        public int? SurveyCreditBalance => surveyReceiptReadable ? (surveyReceipt?.Wage ?? 0) : null;
        internal string SurveyReceiptCode => surveyReceiptReadable ? surveyReceipt?.ShortCode : null;

        internal void SetSurveyReceipt(bool readable, ActiveTripStore.SurveyReceipt? receipt)
        {
            surveyReceiptReadable = readable;
            // A historical report recovered through F9 doesn't erase a verified paid receipt for the profile.
            if (!receipt.HasValue || receipt.Value.Wage > 0 || (surveyReceipt?.Wage ?? 0) == 0)
                surveyReceipt = receipt;
        }

        public void Initialize(PrototypeRoute journey, PrototypeFieldMap map, PrototypeSurvival survivalSystem)
        {
            if (route != null)
            {
                route.JourneyCompleted -= HandleJourneyCompleted;
            }

            route = journey;
            fieldMap = map;
            survival = survivalSystem;
            IsOpen = false;
            recordedCompletion = route != null ? route.CompletionCount : 0;
            committedBeforeEvent = -1;

            string root = string.IsNullOrEmpty(StorageRootOverride) ? Application.persistentDataPath : StorageRootOverride;
            store = new ExpeditionJournalStore(root);
            store.Load();
            if (store.State == ExpeditionJournalStore.LoadState.Unreadable)
            {
                Debug.LogWarning("Expedition journal: saved file could not be read; it is kept unchanged.");
            }
            history = new ExpeditionJournalHistory(root);
            history.Load();
            historyPage = 0;
            lastArchiveResult = null;
            ClearNavRects();
            if (history.State == ExpeditionJournalHistory.LoadState.Unreadable)
            {
                Debug.LogWarning("Expedition journal: trip history could not be read; it is kept unchanged and hidden.");
            }

            if (route != null)
            {
                route.JourneyCompleted += HandleJourneyCompleted;
            }
        }

        // Before an unrelated trip overwrites the last receipt, preserve it independently. This is also
        // how a later run repairs a crash between publishing a journal entry and publishing its marker.
        internal bool ProtectLatestTripReceipt(Func<string, bool> protect)
        {
            string prior = Entry?.tripId;
            return string.IsNullOrEmpty(prior) || protect(prior);
        }

        internal bool TryCommitSavedTrip(string tripId, double elapsedSeconds, Func<string, bool> protect)
        {
            if (store == null || store.State == ExpeditionJournalStore.LoadState.Unreadable
                || route == null || !route.ReachedJunction || !route.ReachedDestination || route.ReturnedToTrailhead
                || route.CompletedCheckpoints != 2 || route.TotalCheckpoints != 3 || !ActiveTripSnapshot.IsTripId(tripId))
                return false;
            if (Entry?.tripId != tripId)
            {
                if (!ProtectLatestTripReceipt(protect)) return false;
                if (!WriteCompletedEntry(CreateEntry(tripId, elapsedSeconds))) return false;
            }

            // The journal now carries durable proof even if this marker operation fails or Unity exits here.
            protect(tripId);
            committedBeforeEvent = route.CompletionCount + 1;
            return true;
        }

        private void HandleJourneyCompleted()
        {
            if (route != null && route.CompletionCount == committedBeforeEvent)
            {
                recordedCompletion = route.CompletionCount;
                return;
            }
            // Reuse the route's single ordered 3/3 return signal, and record each completion at most once.
            if (route == null || !route.HasJunctionCheckpoint || !route.ReturnedToTrailhead || !route.ReachedJunction
                || !route.ReachedDestination || route.TotalCheckpoints != 3 || route.CompletedCheckpoints != route.TotalCheckpoints
                || route.CompletionCount == recordedCompletion)
            {
                RejectedCompletionCount++;
                return;
            }
            recordedCompletion = route.CompletionCount;

            WriteCompletedEntry(CreateEntry(null, route.RoundTripElapsedSeconds));
        }

        // Use actual traversed paths rather than the planning choice. This same entry records the optional
        // completed-trip ID atomically with the journal, before a saved run's one 3/3 event.
        private ExpeditionJournalEntry CreateEntry(string tripId, double elapsedSeconds) => new()
        {
            schemaVersion = ExpeditionJournalStore.SchemaVersion,
            tripId = tripId,
            route = ExpeditionJournalStore.RouteId,
            outboundTrail = route.OutboundTrail.ToString(),
            returnTrail = route.ReturnTrail.ToString(),
            distanceMeters = route.RoundTripDistance,
            durationSeconds = elapsedSeconds,
            checkpointsCompleted = route.TotalCheckpoints,
            checkpointsTotal = route.TotalCheckpoints,
            walkedAscentCentimetres = ExpeditionJournalEntry.EncodeWalkedAscent(route.WalkedAscentMetres)
        };

        private bool WriteCompletedEntry(ExpeditionJournalEntry entry)
        {
            // Only a readable latest receipt can become history; an unreadable file is preserved by the store as before.
            ExpeditionJournalEntry replaced = store.State == ExpeditionJournalStore.LoadState.Loaded ? store.Entry : null;
            if (store.TrySave(entry, out string error))
            {
                SaveCount++;
                LastSaveError = null;
                ArchiveReplacedReceipt(replaced, entry);
                return true;
            }
            LastSaveError = error;
            Debug.LogWarning($"Expedition journal: could not save the completed round trip ({error}).");
            return false;
        }

        // After the newer receipt is durable. Best effort and isolated: its outcome never changes the completion result.
        private void ArchiveReplacedReceipt(ExpeditionJournalEntry replaced, ExpeditionJournalEntry current)
        {
            if (replaced == null || history == null) return;
            try
            {
                ExpeditionJournalHistory.ArchiveResult result = history.TryArchive(replaced, current);
                lastArchiveResult = result;
                if (result == ExpeditionJournalHistory.ArchiveResult.Failed || result == ExpeditionJournalHistory.ArchiveResult.Unreadable)
                    Debug.LogWarning($"Expedition journal: earlier trip not added to history ({result}).");
            }
            catch (Exception exception)
            {
                lastArchiveResult = ExpeditionJournalHistory.ArchiveResult.Failed;
                Debug.LogWarning($"Expedition journal: earlier trip not added to history ({exception.GetType().Name}).");
            }
            historyPage = Mathf.Clamp(historyPage, 0, VisibleHistoryCount);
            ClearNavRects();
        }

        private void ClearNavRects()
        {
            olderRect = newerRect = Rect.zero;
            navPaint = default;
        }

        private float JournalTop => route != null && route.PanelRect.height > 0f
            ? route.PanelRect.yMax + PrototypeHud.PanelGap : PrototypeHud.Margin;

        private bool NavPaintStillValid =>
            navPaint.OpenEpoch == openEpoch && openEpoch > 0 && navPaint.Page == historyPage
            && navPaint.Count == VisibleHistoryCount && navPaint.Width == Screen.width && navPaint.Height == Screen.height
            && navPaint.Scale == PrototypeHud.Scale && navPaint.Top == JournalTop;

        // History pages exclude anything that is the current latest trip, so an archived copy can never stand in for it.
        internal int VisibleHistoryCount
        {
            get
            {
                if (history == null || history.State != ExpeditionJournalHistory.LoadState.Loaded) return 0;
                int count = 0;
                for (int i = 0; i < history.Count; i++)
                    if (!IsCurrentTrip(history.NewestFirst(i))) count++;
                return count;
            }
        }

        internal ExpeditionJournalEntry VisibleHistory(int page)
        {
            if (page < 1 || history == null || history.State != ExpeditionJournalHistory.LoadState.Loaded) return null;
            for (int i = 0, seen = 0; i < history.Count; i++)
            {
                ExpeditionJournalEntry entry = history.NewestFirst(i);
                if (IsCurrentTrip(entry)) continue;
                if (++seen == page) return entry;
            }
            return null;
        }

        // Honest, non-blocking disclosure in the existing note row of the latest page (after the latest-save error).
        private string HistoryNote =>
            history == null ? null
            : history.State == ExpeditionJournalHistory.LoadState.Unreadable ? "Lịch sử cũ không đọc được · Giữ nguyên"
            : lastArchiveResult == ExpeditionJournalHistory.ArchiveResult.Failed ? "Chưa thêm được chuyến trước vào lịch sử"
            : history.State == ExpeditionJournalHistory.LoadState.Loaded && history.Count >= ExpeditionJournalHistory.MaxEntries
                ? $"Đủ {ExpeditionJournalHistory.MaxEntries} bản cũ · Không ghi thêm" : null;

        private bool IsCurrentTrip(ExpeditionJournalEntry entry) =>
            store != null && store.State == ExpeditionJournalStore.LoadState.Loaded
            && ExpeditionJournalHistory.SameReceipt(entry, store.Entry);

        // Mouse only: no new key, so walking, J and every HUD shortcut keep their meaning. A click counts only on the
        // control drawn in the last repaint, never where the minimap or the hotbar sits.
        private void HandleHistoryClick()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            Vector2 p = mouse.position.ReadValue();
            p.y = PrototypeHud.ScreenHeight - p.y;
            if (controls == null) controls = GetComponent<PrototypeControls>();
            if (controls != null && controls.DockRect.Contains(p)) return;
            if (fieldMap != null && fieldMap.TryGetMinimapLayout(out PrototypeFieldMap.MinimapLayout minimap)
                && (minimap.Panel.Contains(p) || minimap.Rail.Contains(p))) return;
            if (!NavPaintStillValid) { ClearNavRects(); return; } // stale layout: inert until the next valid repaint
            int count = VisibleHistoryCount;
            int before = historyPage;
            if (olderRect.width > 0f && olderRect.Contains(p) && historyPage < count) historyPage++;
            else if (newerRect.width > 0f && newerRect.Contains(p) && historyPage > 0) historyPage--;
            if (historyPage != before) ClearNavRects(); // the new page must be painted before another click counts
        }

        private void Update()
        {
            if (route == null)
            {
                return;
            }

            // M and C take over the screen; the journal steps aside instead of stacking a second panel.
            if (IsOpen && ((fieldMap != null && fieldMap.IsOpen) || (survival != null && survival.IsConditionPanelOpen)))
            {
                IsOpen = false;
                openEpoch++;
            }
            // The raised wrist GPS view closes the journal and J does nothing until the wrist is lowered.
            if (PrototypeHud.NormalHudSuppressed)
            {
                if (IsOpen) openEpoch++;
                IsOpen = false;
                historyPage = 0;
                ClearNavRects();
                return;
            }
            if (!IsOpen)
            {
                historyPage = 0;
                ClearNavRects();
            }

            Keyboard keyboard = Keyboard.current;
            RefreshBinding(keyboard);
            if (toggleKey == null || !toggleKey.wasPressedThisFrame)
            {
                if (IsOpen) HandleHistoryClick();
                int clamped = Mathf.Clamp(historyPage, 0, VisibleHistoryCount);
                if (clamped != historyPage) { historyPage = clamped; ClearNavRects(); }
                return;
            }

            IsOpen = !IsOpen;
            openEpoch++;
            historyPage = 0; // every open (and close) starts again at the latest receipt
            ClearNavRects();
            if (IsOpen)
            {
                if (fieldMap != null && fieldMap.IsOpen) fieldMap.Toggle();
                if (survival != null && survival.IsConditionPanelOpen) survival.ToggleConditionPanel();
            }
        }

        private void RefreshBinding(Keyboard keyboard)
        {
            string layout = keyboard?.keyboardLayout;
            if (keyboard == activeKeyboard && layout == keyboardLayout)
            {
                return;
            }
            activeKeyboard = keyboard;
            keyboardLayout = layout;
            toggleKey = null;
            if (keyboard == null)
            {
                return;
            }

            KeyControl candidate = keyboard.FindKeyOnCurrentKeyboardLayout("j") ?? keyboard.jKey;
            // Bind J only while it does not collide with a movement or HUD key.
            if (candidate == null
                || candidate == keyboard.wKey || candidate == keyboard.aKey
                || candidate == keyboard.sKey || candidate == keyboard.dKey
                || candidate == keyboard.mKey || candidate == keyboard.rKey
                || candidate == keyboard.vKey || candidate == keyboard.eKey
                || candidate == keyboard.fKey || candidate == keyboard.cKey
                || candidate == keyboard.gKey || candidate == keyboard.hKey)
            {
                return;
            }
            toggleKey = candidate;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || route == null || PrototypeHud.NormalHudSuppressed)
            {
                return;
            }
            if (!IsOpen)
            {
                PanelRect = Rect.zero;
                ClearNavRects();
                return;
            }

            EnsureStyles();
            int previousDepth = GUI.depth;
            GUI.depth = -4;

            float s = PrototypeHud.Scale;
            float margin = PrototypeHud.Margin;
            float width = PrototypeHud.RightRailWidth;
            float pad = Mathf.Round(16f * s);
            float headerH = Mathf.Round(32f * s);
            float subH = Mathf.Round(26f * s);
            float divGap = Mathf.Round(10f * s);
            float noteH = Mathf.Round(24f * s);
            int historyCount = VisibleHistoryCount;
            int page = Mathf.Clamp(historyPage, 0, historyCount);
            ExpeditionJournalEntry shown = page == 0
                ? (store.State == ExpeditionJournalStore.LoadState.Loaded ? store.Entry : null)
                : VisibleHistory(page);
            bool viewingHistory = page > 0 && shown != null;
            bool hasEntry = shown != null;
            // The VT-01 receipt belongs to the profile, not to an older trip: it is shown only with the latest.
            bool showSurvey = !viewingHistory && (!SurveyReceiptReadable || SurveyCompleted);
            int surveyRows = !showSurvey ? 0 : !SurveyReceiptReadable ? 1 : SurveyCompleted ? 2 : 0;
            float? walkedAscent = hasEntry ? shown.WalkedAscentMetres : null;
            int rows = (hasEntry ? 5 : 2) + (walkedAscent.HasValue ? 1 : 0) + surveyRows + (historyCount > 0 ? 1 : 0);

            // Sits in the right rail under the route card, where the guide, GPS watch and C panel take turns.
            float top = JournalTop;
            float bottom = Screen.height - margin;
            float fixedH = pad * 2f + headerH + divGap + subH + divGap + (hasEntry ? divGap + noteH : 0f)
                + (showSurvey ? divGap : 0f);
            float rowH = Mathf.Clamp(Mathf.Floor((bottom - top - fixedH) / rows), Mathf.Round(22f * s), Mathf.Round(34f * s));
            Rect panel = new(Screen.width - margin - width, top, width, fixedH + rowH * rows);
            PanelRect = panel;
            PrototypeHud.DrawRoundedPanel(panel, PrototypeHud.Background, PrototypeHud.WarmBorderStrong);

            float x = panel.x + pad;
            float innerW = panel.width - pad * 2f;
            float y = panel.y + pad;

            const string title = "Nhật ký hành trình";
            const string close = "[J] Đóng";
            float closeW = Mathf.Round(76f * s);
            float iconW = Mathf.Round(28f * s);
            PrototypeHud.DrawIcon(HudIcon.Flag, new Rect(x, y + 4f * s, 23f * s, 23f * s), PrototypeHud.Cream, PrototypeHud.Accent);
            Rect titleRect = new(x + iconW, y, innerW - iconW - closeW, headerH);
            Rect closeRect = new(x + innerW - closeW, y, closeW, headerH);
            PrototypeHud.DrawShadowLabel(titleRect, title, titleStyle);
            GUI.Label(closeRect, close, closeStyle);
            bool clipped = PrototypeHud.IsTextClipped(title, titleStyle, titleRect.width)
                || PrototypeHud.IsTextClipped(close, closeStyle, closeRect.width);
            y += headerH;
            PrototypeHud.Fill(new Rect(x, y, innerW, 1f), PrototypeHud.Divider);
            y += divGap;

            string subtitle = viewingHistory ? $"Thung lũng Thông · Chuyến trước {page}/{historyCount}"
                : "Thung lũng Thông · Khứ hồi gần nhất";
            Rect subRect = new(x, y, innerW, subH);
            GUI.Label(subRect, subtitle, subtitleStyle);
            clipped |= PrototypeHud.IsTextClipped(subtitle, subtitleStyle, subRect.width);
            y += subH + divGap;

            ClearNavRects();
            if (historyCount > 0)
            {
                // Only while J is open and an earlier trip exists. Clickable halves; the end of the list is muted.
                float half = Mathf.Floor(innerW * .5f);
                Rect older = new(x, y, half - Mathf.Round(4f * s), rowH);
                Rect newer = new(x + half + Mathf.Round(4f * s), y, innerW - half - Mathf.Round(4f * s), rowH);
                bool canOlder = page < historyCount, canNewer = page > 0;
                clipped |= NavButton(older, "‹ Chuyến trước", canOlder, TextAnchor.MiddleLeft);
                clipped |= NavButton(newer, page == 1 ? "Gần nhất ›" : "Mới hơn ›", canNewer, TextAnchor.MiddleRight);
                // Armed only for a page in sync with the state; otherwise the next repaint arms them.
                if (page == historyPage)
                {
                    if (canOlder) olderRect = older;
                    if (canNewer) newerRect = newer;
                    navPaint = new NavPaint
                    {
                        OpenEpoch = openEpoch, Page = historyPage, Count = historyCount, Width = Screen.width,
                        Height = Screen.height, Scale = PrototypeHud.Scale, Top = top
                    };
                }
                y += rowH;
            }

            if (hasEntry)
            {
                ExpeditionJournalEntry entry = shown;
                clipped |= Row("Lượt đi", DescribeTrail(entry.outboundTrail), valueStyle);
                clipped |= Row("Lượt về", DescribeTrail(entry.returnTrail), valueStyle);
                clipped |= Row("Tổng quãng đường", $"{entry.distanceMeters:F0} m", valueStyle);
                if (walkedAscent is float measuredAscent)
                    clipped |= Row("Độ cao đã leo", $"{measuredAscent:F1} m", valueStyle);
                clipped |= Row("Tổng thời gian", FormatDuration(entry.durationSeconds), valueStyle);
                clipped |= Row("Mốc hoàn thành", $"{entry.checkpointsCompleted}/{entry.checkpointsTotal} mốc", doneStyle);

                y += divGap;
                PrototypeHud.Fill(new Rect(x, y - Mathf.Round(5f * s), innerW, 1f), PrototypeHud.Divider);
                string note = viewingHistory ? "Bản ghi cũ · chỉ để xem"
                    : LastSaveError != null ? "Chưa lưu được chuyến mới vào máy"
                    : HistoryNote ?? (historyCount > 0 ? "Chuyến gần nhất là bản ghi chính"
                        : "Chỉ giữ chuyến khứ hồi hợp lệ gần nhất");
                Rect noteRect = new(x, y, innerW, noteH);
                GUI.Label(noteRect, note, noteStyle);
                clipped |= PrototypeHud.IsTextClipped(note, noteStyle, noteRect.width);
                y += noteH;
            }
            else
            {
                bool unreadable = store.State == ExpeditionJournalStore.LoadState.Unreadable;
                string first = unreadable ? "Không đọc được nhật ký đã lưu" : "Chưa có chuyến nào được ghi";
                string second = unreadable ? "Tệp cũ được giữ, chuyến sau sẽ ghi mới"
                    : "Qua 3/3 mốc rồi về trạm nghỉ để ghi";
                Rect firstRect = new(x, y, innerW, rowH);
                Rect secondRect = new(x, y + rowH, innerW, rowH);
                GUI.Label(firstRect, first, emptyStyle);
                GUI.Label(secondRect, second, noteStyle);
                clipped |= PrototypeHud.IsTextClipped(first, emptyStyle, firstRect.width)
                    || PrototypeHud.IsTextClipped(second, noteStyle, secondRect.width);
                y += rowH * 2f;
            }
            if (showSurvey)
            {
                y += divGap;
                PrototypeHud.Fill(new Rect(x, y - Mathf.Round(5f * s), innerW, 1f), PrototypeHud.Divider);
                if (!SurveyReceiptReadable)
                {
                    clipped |= Summary("VT-01 · Chưa đọc được biên nhận", noteStyle);
                }
                else
                {
                    int wage = SurveyCreditBalance.GetValueOrDefault();
                    clipped |= Summary(wage > 0 ? $"VT-01 · Hoàn tất · Tiền công: {wage}" : "VT-01 · Hoàn tất · Bản cũ không tiền công", emptyStyle);
                    clipped |= Summary($"Mã biên nhận: {SurveyReceiptCode}", noteStyle);
                }
            }

            LastTextClipped = clipped;
            GUI.depth = previousDepth;

            bool NavButton(Rect rect, string text, bool enabled, TextAnchor anchor)
            {
                // Shared action palette (minimap zoom, U-panel reset): raised when usable, a faint well at the end of the list.
                PrototypeHud.DrawRoundedPanel(rect, enabled ? PrototypeHud.ActionFill : PrototypeHud.ActionDisabledFill,
                    enabled ? PrototypeHud.WarmBorder : PrototypeHud.ActionDisabledBorder);
                Rect textRect = new(rect.x + Mathf.Round(8f * s), rect.y, rect.width - Mathf.Round(16f * s), rect.height);
                TextAnchor previousAnchor = noteStyle.alignment;
                Color previousColor = noteStyle.normal.textColor;
                noteStyle.alignment = anchor;
                noteStyle.normal.textColor = enabled ? PrototypeHud.Cream : PrototypeHud.ActionDisabledContent;
                GUI.Label(textRect, text, noteStyle);
                noteStyle.alignment = previousAnchor;
                noteStyle.normal.textColor = previousColor;
                return PrototypeHud.IsTextClipped(text, noteStyle, textRect.width);
            }

            bool Summary(string text, GUIStyle style)
            {
                Rect rect = new(x, y, innerW, rowH);
                GUI.Label(rect, text, style);
                y += rowH;
                return PrototypeHud.IsTextClipped(text, style, rect.width);
            }

            bool Row(string label, string value, GUIStyle style)
            {
                float labelW = Mathf.Round(168f * s);
                Rect labelRect = new(x, y, labelW, rowH);
                Rect valueRect = new(x + labelW, y, innerW - labelW, rowH);
                GUI.Label(labelRect, label, labelStyle);
                GUI.Label(valueRect, value, style);
                y += rowH;
                return PrototypeHud.IsTextClipped(label, labelStyle, labelRect.width)
                    || PrototypeHud.IsTextClipped(value, style, valueRect.width);
            }
        }

        private static string DescribeTrail(string trail)
        {
            return trail switch
            {
                nameof(PrototypeRoute.Trail.Direct) => "Lối dốc",
                nameof(PrototypeRoute.Trail.Gentle) => "Lối thoải",
                nameof(PrototypeRoute.Trail.Mixed) => "Cả hai lối",
                _ => "Đường chung"
            };
        }

        private static string FormatDuration(double seconds)
        {
            string text = $"{TimeSpan.FromSeconds(seconds):mm\\:ss}";
            return seconds >= 3600d ? $"{(int)(seconds / 3600d)}:{text}" : text;
        }

        private void EnsureStyles()
        {
            int key = Mathf.RoundToInt(PrototypeHud.Scale * 100f);
            if (titleStyle != null && cachedScaleKey == key)
            {
                return;
            }
            cachedScaleKey = key;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(20), fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft, normal = { textColor = PrototypeHud.Accent }
            };
            closeStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(14), fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight, normal = { textColor = PrototypeHud.CreamMuted }
            };
            subtitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(16), fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft, normal = { textColor = PrototypeHud.Cream }
            };
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(16),
                alignment = TextAnchor.MiddleLeft, normal = { textColor = PrototypeHud.CreamMuted }
            };
            valueStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(17), fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight, normal = { textColor = PrototypeHud.Cream }
            };
            doneStyle = new GUIStyle(valueStyle) { normal = { textColor = PrototypeHud.CompleteGreen } };
            noteStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(14),
                alignment = TextAnchor.MiddleLeft, normal = { textColor = PrototypeHud.CreamMuted }
            };
            emptyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = PrototypeHud.FontSize(17), fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft, normal = { textColor = PrototypeHud.Cream }
            };
        }

        private void OnDestroy()
        {
            if (route != null)
            {
                route.JourneyCompleted -= HandleJourneyCompleted;
            }
        }
    }
}
