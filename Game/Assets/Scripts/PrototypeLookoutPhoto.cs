using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;

namespace TrekkingOnline.Prototype
{
    // VT-VIEW: one camera-only render per shutter press. The preview stays volatile unless the player
    // explicitly keeps it. No secondary live camera, global time change, world data or sharing.
    [DefaultExecutionOrder(20)] // the shutter sees the orbit's settled LateUpdate camera
    public sealed class PrototypeLookoutPhoto : MonoBehaviour
    {
        internal const float Radius = 4.5f;
        internal const float Height = 2.5f;
        internal const float StopSpeed = .15f;

        // Isolated tests set this before Awake, like the trip and journal stores. No production path prompt.
        public static string StorageRootOverride;
        public enum PhotoSaveStatus { NotSaved, Saved, Failed }
        internal enum Phase { Closed, Framing, Pending, Preview }
        private Phase phase;
        private PrototypeWalker walker;
        private PrototypeOrbitCamera orbit;
        private PrototypeSurvival survival;
        private Camera source;
        private Vector3 lookout;
        private Keyboard activeKeyboard;
        private string activeLayout;
        private KeyControl photoKey;
        private RenderTexture preview;
        private string photoRoot;
        private Guid saveKey;
        private DateTime saveRequestUtc;
        private bool saveRequested;
        private bool priorFirstPerson, lostFocus, rendererRejected;
        private float priorYaw, priorPitch;
        private GUIStyle caption;
        private int captionSize;

        public bool IsFraming => phase == Phase.Framing || phase == Phase.Pending;
        public bool IsPreviewOpen => phase == Phase.Preview;
        public RenderTexture PreviewTexture => preview;
        public Camera CaptureCamera => source;
        public int CaptureCount { get; private set; }
        public int SaveCount { get; private set; }
        public int SaveAttemptCount { get; private set; }
        public PhotoSaveStatus SaveStatus { get; private set; }
        public string SavedPhotoPath { get; private set; }
        public bool Supported => !rendererRejected && source != null && source.isActiveAndEnabled
            && source.targetTexture == null && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null
            && GraphicsSettings.currentRenderPipeline != null;
        internal bool OfferShortcut { get; private set; }

        private void Awake() =>
            photoRoot = string.IsNullOrEmpty(StorageRootOverride) ? Application.persistentDataPath : StorageRootOverride;

        internal void Initialize(PrototypeWalker player, PrototypeOrbitCamera camera, PrototypeSurvival body, Vector3 spot)
        {
            walker = player;
            orbit = camera;
            survival = body;
            source = camera != null ? camera.GetComponent<Camera>() : null;
            lookout = spot;
            if (walker != null) walker.Respawned += OnRespawn;
        }

        internal static bool IsSafeSpot(Vector3 offset, bool grounded, float airborne, float speed) =>
            grounded && airborne == 0f && speed >= 0f && speed <= StopSpeed
            && Mathf.Abs(offset.y) <= Height && offset.x * offset.x + offset.z * offset.z <= Radius * Radius;

        private bool CanStay => !lostFocus && Supported && Time.timeScale > 0f && walker != null && orbit != null
            && !orbit.LookLocked && survival != null && !survival.IsResting && survival.UrgentAlert == null
            && IsSafeSpot(walker.transform.position - lookout, walker.IsGrounded, walker.AirborneSeconds, walker.CurrentSpeed);

        internal static Phase NextPhaseOnPhotoPress(Phase current, bool eligible) => current switch
        {
            Phase.Closed when eligible => Phase.Framing,
            Phase.Framing => Phase.Pending,
            Phase.Preview => Phase.Framing,
            _ => current
        };

        // Controls calls this before the regular keyboard handling. The owner makes the established HUD/key suppression
        // branch apply, but never changes the raised wrist's separate ownership or any user preference.
        internal void HandleInput(Keyboard keyboard, bool movementHeld, bool otherOverlay, bool clicked)
        {
            RefreshBinding(keyboard);
            bool active = phase != Phase.Closed;
            OfferShortcut = !active && !otherOverlay && !movementHeld && photoKey != null && CanStay;
            if (active && (!CanStay || movementHeld || photoKey == null
                || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)))
            {
                Close();
                return;
            }

            KeyControl saveKeyControl = keyboard?.enterKey;
            if (saveKeyControl != null && saveKeyControl.wasPressedThisFrame && phase == Phase.Preview)
            {
                if (AcceptKeepPress(phase, SaveStatus, saveRequested, clicked || HasChord(keyboard, saveKeyControl)))
                    saveRequested = true;
                return;
            }

            if (photoKey == null || !photoKey.wasPressedThisFrame || clicked || HasChord(keyboard, photoKey)) return;
            Phase next = NextPhaseOnPhotoPress(phase, OfferShortcut);
            if (phase == Phase.Closed && next == Phase.Framing)
            {
                if (!PrototypeHud.TryAcquireLookoutPhoto(this)) return;
                priorFirstPerson = orbit.IsFirstPerson;
                priorYaw = orbit.Yaw;
                priorPitch = orbit.Pitch;
                OfferShortcut = false;
            }
            else if (phase == Phase.Preview && next == Phase.Framing) ReleasePreview();
            phase = next;
        }

        internal static bool AcceptKeepPress(Phase current, PhotoSaveStatus status, bool pending, bool competingInput) =>
            current == Phase.Preview && status != PhotoSaveStatus.Saved && !pending && !competingInput;

        private void LateUpdate()
        {
            if (phase == Phase.Closed) return;
            if (!CanStay || (phase == Phase.Preview && (preview == null || !preview.IsCreated())))
            {
                Close();
                return;
            }
            if (phase == Phase.Preview && saveRequested)
            {
                saveRequested = false;
                TryKeepPreview();
                return;
            }
            if (phase != Phase.Pending) return;
            if (!TryCapture())
            {
                Close();
                rendererRejected = true; // unknown render path: return control, do not present a blank or retry in a loop
                survival?.ShowHudNotice("Không chụp được với chế độ đồ họa này.");
                return;
            }
            phase = Phase.Preview;
            CaptureCount++;
        }

        private void TryKeepPreview()
        {
            // Freeze one file identity for this preview, including explicit retries. Never resubmit the camera.
            if (saveKey == Guid.Empty)
            {
                saveKey = Guid.NewGuid();
                saveRequestUtc = DateTime.UtcNow;
            }
            SaveAttemptCount++;
            var previous = RenderTexture.active;
            Texture2D cpu = null;
            byte[] png;
            try
            {
                cpu = new Texture2D(preview.width, preview.height, TextureFormat.RGB24, false, false)
                    { hideFlags = HideFlags.DontSave };
                RenderTexture.active = preview;
                cpu.ReadPixels(new Rect(0, 0, preview.width, preview.height), 0, 0, false);
                png = cpu.EncodeToPNG();
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Lookout photo could not be encoded ({error.GetType().Name}).");
                SaveStatus = PhotoSaveStatus.Failed;
                return;
            }
            finally
            {
                RenderTexture.active = previous;
                if (cpu != null) Destroy(cpu);
            }

            if (!LookoutPhotoArchive.TryWrite(photoRoot, saveKey, saveRequestUtc, png, out string path))
            {
                SaveStatus = PhotoSaveStatus.Failed;
                return;
            }
            SavedPhotoPath = path;
            SaveStatus = PhotoSaveStatus.Saved;
            SaveCount++;
        }

        internal static Vector2Int PhotoSize(int width, int height)
        {
            if (width < 16 || height < 16) return Vector2Int.zero;
            float scale = Mathf.Min(1f, Mathf.Min(1280f / width, 720f / height));
            var fit = new Vector2Int(Mathf.RoundToInt(width * scale), Mathf.RoundToInt(height * scale));
            return fit.x >= 16 && fit.y >= 16 ? fit : Vector2Int.zero;
        }

        private bool TryCapture()
        {
            Vector2Int size = PhotoSize(source.pixelWidth, source.pixelHeight);
            if (size.x == 0 || !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGB32)) return false;
            RenderTexture target = null;
            RenderTexture before = RenderTexture.active;
            RenderTexture cameraTarget = source.targetTexture;
            CameraType cameraType = source.cameraType;
            int renders = 0;
            void Rendered(ScriptableRenderContext _, Camera camera)
            {
                if (camera == source && camera.targetTexture == target) renders++;
            }

            try
            {
                target = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                {
                    name = "VT-VIEW Photo Preview",
                    antiAliasing = 1,
                    useMipMap = false,
                    autoGenerateMips = false,
                    hideFlags = HideFlags.DontSave
                };
                if (!target.Create()) return false;
                // Follow Camera has no overlay stack or camera Canvas. URP's offscreen target does not run
                // the screen overlay pass, and the modal below is drawn by OnGUI on the real screen only.
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (!RenderPipeline.SupportsRenderRequest(source, request)) return false;
                RenderPipelineManager.endCameraRendering += Rendered;
                RenderPipeline.SubmitRenderRequest(source, request);
                if (renders != 1 || !target.IsCreated()) return false;
                preview = target;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Lookout photo request failed ({error.GetType().Name}); returning to the trail.");
                return false;
            }
            finally
            {
                RenderPipelineManager.endCameraRendering -= Rendered;
                if (source != null)
                {
                    if (source.targetTexture != cameraTarget) source.targetTexture = cameraTarget;
                    if (source.cameraType != cameraType) source.cameraType = cameraType;
                }
                RenderTexture.active = before;
                if (target != null && target != preview) Dispose(target);
            }
        }

        private static bool HasChord(Keyboard keyboard, KeyControl candidate)
        {
            if (keyboard == null) return true;
            if (keyboard.shiftKey.isPressed || keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed
                || keyboard.leftMetaKey.isPressed || keyboard.rightMetaKey.isPressed) return true;
            foreach (KeyControl other in keyboard.allKeys)
                if (other != candidate && other.wasPressedThisFrame) return true;
            return false;
        }

        private void RefreshBinding(Keyboard keyboard)
        {
            string layout = keyboard?.keyboardLayout;
            if (keyboard == activeKeyboard && layout == activeLayout) return;
            activeKeyboard = keyboard;
            activeLayout = layout;
            photoKey = null;
            if (keyboard == null) return;

            KeyControl candidate = keyboard.FindKeyOnCurrentKeyboardLayout("p") ?? keyboard.pKey;
            // Same physical layout rules as W/A/S/D, wrist, HUD, and station B. Never claim their fallback,
            // even if a remapped key currently uses an unusual glyph. Refuse digit or function aliases too.
            if (candidate == null || candidate.keyCode < Key.A || candidate.keyCode > Key.Z) return;
            const string reserved = "wasdmrvefcgjhnoutb";
            foreach (char letter in reserved)
            {
                string glyph = letter.ToString();
                KeyControl physical = keyboard[(Key)((int)Key.A + letter - 'a')];
                if (candidate == physical || candidate == keyboard.FindKeyOnCurrentKeyboardLayout(glyph)) return;
            }
            photoKey = candidate;
        }

        private void OnGUI()
        {
            if (phase == Phase.Closed || Event.current.type != EventType.Repaint) return;
            float w = PrototypeHud.ScreenWidth, h = PrototypeHud.ScreenHeight;
            if (w < 120f || h < 120f) return;
            int oldDepth = GUI.depth;
            GUI.depth = -8;
            if (IsPreviewOpen && preview != null)
            {
                var screen = new Rect(0, 0, w, h);
                PrototypeHud.Fill(screen, PrototypeHud.BackgroundDeep);
                GUI.DrawTexture(screen, preview, ScaleMode.ScaleToFit, false);
            }
            else
            {
                // The short edge guides are inset from the full recorded frame and are never in the captured image.
                float inset = Mathf.Clamp(Mathf.Min(w, h) * .025f, 8f, 28f);
                float segment = Mathf.Clamp(h * .055f, 14f, 38f);
                Mark(inset, inset, segment, segment);
                Mark(w-inset, inset, -segment, segment);
                Mark(inset, h-inset, segment, -segment);
                Mark(w-inset, h-inset, -segment, -segment);
            }

            int font = PrototypeHud.FontSize(15);
            if (caption == null || captionSize != font)
            {
                captionSize = font;
                caption = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                    fontSize = font,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = PrototypeHud.Cream }
                };
            }
            float width = Mathf.Min(w * .94f, Mathf.Max(480f, 545f * PrototypeHud.Scale));
            var card = new Rect((w-width)*.5f, h-61f, width, 44f);
            PrototypeHud.DrawRoundedPanel(card, PrototypeHud.BackgroundDeep, PrototypeHud.WarmBorderStrong);
            string hint = !IsPreviewOpen ? "Ngắm ảnh · Chuột phải xoay · P Chụp · Esc Thoát" : SaveStatus switch
            {
                PhotoSaveStatus.Saved => "Đã lưu ảnh · P Ngắm lại · Esc Thoát",
                PhotoSaveStatus.Failed => "Chưa lưu được · Enter Thử lại · Esc Thoát",
                _ => "Enter Lưu ảnh · P Ngắm lại · Esc Thoát"
            };
            GUI.Label(card, hint, caption);
            GUI.depth = oldDepth;
        }

        private static void Mark(float x, float y, float dx, float dy)
        {
            var start = new Vector2(x, y);
            PrototypeHud.DrawLine(start, new Vector2(x+dx, y), 2f, PrototypeHud.Cream);
            PrototypeHud.DrawLine(start, new Vector2(x, y+dy), 2f, PrototypeHud.Cream);
        }

        private void OnApplicationFocus(bool focused)
        {
            lostFocus = !focused;
            if (!focused) Close();
        }

        private void OnRespawn() => Close(restoreView: false);
        private void OnDisable() => Close(restoreView: true);
        private void OnDestroy()
        {
            Close(restoreView: false);
            if (walker != null) walker.Respawned -= OnRespawn;
        }

        private void Close(bool restoreView = true)
        {
            if (phase == Phase.Closed) return;
            phase = Phase.Closed;
            OfferShortcut = false;
            PrototypeHud.ReleaseLookoutPhoto(this);
            if (restoreView && orbit != null && !orbit.LookLocked) orbit.RestoreView(priorFirstPerson, priorYaw, priorPitch);
            ReleasePreview();
        }

        private void ReleasePreview()
        {
            saveRequested = false;
            saveKey = Guid.Empty;
            saveRequestUtc = default;
            SaveStatus = PhotoSaveStatus.NotSaved;
            SavedPhotoPath = null;
            if (preview == null) return;
            Dispose(preview);
            preview = null;
        }

        private static void Dispose(RenderTexture texture)
        {
            texture.Release();
            Destroy(texture);
        }
    }
}
