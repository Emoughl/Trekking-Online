using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace TrekkingOnline.Prototype
{
    // On-disk shape of the PC HUD preferences. Values are the nominal preset percentages the player picked
    // (never the resolution-fitted size), so a preset clamped at a small resolution recovers at a larger one.
    [Serializable]
    public sealed class HudPreferencesData
    {
        public int schemaVersion;
        public int hudSizePercent;
        public int panelOpacityPercent;
        // N minimap choice: 1 shown, 2 hidden. 0 (absent in older files) or any other value means the default, shown.
        public int minimapState;
        // "La bàn" (top compass strip) choice: 1 shown, 2 hidden. 0 (absent in older files) or any other value means the default, shown.
        public int compassState;
        // H guide panel fold chosen by the player (H or a click on its header): 1 expanded, 2 folded. 0 (absent in older
        // files) or any other value means the default, expanded. The forced collapse of a short window is never stored here.
        public int guideState;
        // Wrist GPS motion (GDD §26): 1 regular, 2 reduced. 0 (absent in older files) or any other value means the default,
        // regular. A display preference only; no expedition or gameplay data.
        public int motionState;
        // PC mouse look sensitivity (GDD §26 p28), v6: 70, 100 or 140 percent. 0 (absent), any other value, or any file
        // older than v6 means the default, 100. A control preference only; no expedition or gameplay data.
        public int lookSensitivityPercent;
        // "Đảo trục Y" (GDD §26 p28): optional within v6. 1 = off, 2 = on; 0 (absent), any other value or a pre-v6 file means off.
        // Builds that predate it ignore the field and keep loading the rest.
        public int lookInvertYState;
        // Optional within v6: vertical camera angle in degrees. Older files retain the 54° ValleyTrail view.
        public int fieldOfViewDegrees;
    }

    // Small settings file for the HUD size and background-opacity presets, the N minimap choice, the compass strip choice
    // and the H guide fold choice, kept apart from the expedition journal.
    // Each value is validated on its own: a missing, unknown or out-of-range value falls back to its default without
    // discarding the other. Read and write failures only cost the remembered choice, never gameplay.
    public sealed class HudPreferencesStore
    {
        // Test harnesses point this at a sandbox folder before the scene loads. Null means Application.persistentDataPath.
        public static string StorageRootOverride;

        // 2 adds minimapState, 3 adds compassState, 4 adds guideState, 5 adds motionState, 6 adds lookSensitivityPercent.
        // Older files still load; a choice they lack is the default (shown / expanded / regular / 100%). Older builds ignore
        // the newer fields and keep loading the rest.
        public const int SchemaVersion = 6;
        public const int LookSensitivityDefaultPercent = 100;
        public static readonly int[] LookSensitivityPercents = { 70, 100, 140 };
        public const int MinimapShown = 1;
        public const int MinimapHidden = 2;
        public const int CompassShown = 1;
        public const int CompassHidden = 2;
        public const int GuideExpanded = 1;
        public const int GuideFolded = 2;
        public const int MotionRegular = 1;
        public const int MotionReduced = 2;
        public const string FileName = "hud-preferences.json";
        private const string FolderName = "Settings";
        private const int MaxFileBytes = 4 * 1024;

        private readonly string directory;

        public HudPreferencesStore(string rootDirectory)
        {
            directory = Path.Combine(rootDirectory, FolderName);
        }

        public static string DefaultRoot => string.IsNullOrEmpty(StorageRootOverride) ? Application.persistentDataPath : StorageRootOverride;

        public string FilePath => Path.Combine(directory, FileName);

        // Short description of the last load, for diagnostics: "missing", "loaded", "partial", "invalid", "unreadable".
        public string LastLoadStatus { get; private set; } = "missing";

        // The reduced-motion choice last loaded or saved by this instance. The older TrySave overload writes it back
        // unchanged, so a caller that does not know the motion choice never resets it.
        public bool ReducedMotion { get; private set; }

        // The look sensitivity last loaded or saved by this instance (70, 100 or 140). The older TrySave overloads write it
        // back unchanged, so a caller that does not know it never resets it.
        public int LookSensitivityPercent { get; private set; } = LookSensitivityDefaultPercent;

        public const int LookInvertYOff = 1;
        public const int LookInvertYOn = 2;
        // The vertical mouse-look inversion last loaded or saved by this instance; the older TrySave overloads write it back.
        public bool LookInvertY { get; private set; }

        public const int DefaultFieldOfView = 54;
        public static readonly int[] FieldOfViewPresets = { DefaultFieldOfView, 62, 70 };
        public int FieldOfViewDegrees { get; private set; } = DefaultFieldOfView;
        private static bool IsFieldOfView(int degrees) => Array.IndexOf(FieldOfViewPresets, degrees) >= 0;

        public static bool IsLookSensitivityPercent(int percent) => Array.IndexOf(LookSensitivityPercents, percent) >= 0;
        // Returns preset indices; each is -1 when that value is absent or invalid (caller keeps its default).
        // minimapEnabled and compassEnabled are false only for a saved "hidden" choice; absent or invalid means shown.
        // guideFolded is true only for a saved "folded" choice; absent or invalid means expanded.
        public void Load(int[] sizePresets, int[] opacityPresets, out int sizeIndex, out int opacityIndex, out bool minimapEnabled,
            out bool compassEnabled, out bool guideFolded)
        {
            Load(sizePresets, opacityPresets, out sizeIndex, out opacityIndex, out minimapEnabled, out compassEnabled,
                out guideFolded, out _);
        }

        // Same, plus the wrist GPS motion choice: reducedMotion is true only for a saved "reduced" value; absent or invalid
        // means regular (the stock rise).
        public void Load(int[] sizePresets, int[] opacityPresets, out int sizeIndex, out int opacityIndex, out bool minimapEnabled,
            out bool compassEnabled, out bool guideFolded, out bool reducedMotion)
        {
            Load(sizePresets, opacityPresets, out sizeIndex, out opacityIndex, out minimapEnabled, out compassEnabled,
                out guideFolded, out reducedMotion, out _);
        }

        // Same, plus the mouse look sensitivity: 70, 100 or 140 from a v6+ file; anything else is 100.
        public void Load(int[] sizePresets, int[] opacityPresets, out int sizeIndex, out int opacityIndex, out bool minimapEnabled,
            out bool compassEnabled, out bool guideFolded, out bool reducedMotion, out int lookSensitivityPercent)
        {
            Load(sizePresets, opacityPresets, out sizeIndex, out opacityIndex, out minimapEnabled, out compassEnabled,
                out guideFolded, out reducedMotion, out lookSensitivityPercent, out _);
        }

        // Same, plus "Đảo trục Y": true only for a saved "on" value; absent or invalid means off (the stock pitch sign).
        public void Load(int[] sizePresets, int[] opacityPresets, out int sizeIndex, out int opacityIndex, out bool minimapEnabled,
            out bool compassEnabled, out bool guideFolded, out bool reducedMotion, out int lookSensitivityPercent, out bool lookInvertY)
        {
            lookInvertY = LookInvertY = false;
            FieldOfViewDegrees = DefaultFieldOfView;
            lookSensitivityPercent = LookSensitivityPercent = LookSensitivityDefaultPercent;
            reducedMotion = false;
            ReducedMotion = false;
            sizeIndex = -1;
            opacityIndex = -1;
            minimapEnabled = true;
            compassEnabled = true;
            guideFolded = false;
            LastLoadStatus = "missing";
            HudPreferencesData data;
            try
            {
                var info = new FileInfo(FilePath);
                if (!info.Exists)
                {
                    return;
                }
                if (info.Length > MaxFileBytes)
                {
                    LastLoadStatus = "unreadable";
                    return;
                }

                string json = File.ReadAllText(FilePath, Encoding.UTF8);
                data = string.IsNullOrWhiteSpace(json) ? null : JsonUtility.FromJson<HudPreferencesData>(json);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is ArgumentException || exception is NotSupportedException)
            {
                // ArgumentException is also what JsonUtility throws for malformed JSON.
                LastLoadStatus = "unreadable";
                return;
            }

            if (data == null)
            {
                LastLoadStatus = "unreadable";
                return;
            }

            sizeIndex = Array.IndexOf(sizePresets, data.hudSizePercent);
            opacityIndex = Array.IndexOf(opacityPresets, data.panelOpacityPercent);
            // An absent minimap or compass value (older file) is not an error; an unknown one is, and falls back to shown.
            bool minimapValid = data.minimapState == 0 || data.minimapState == MinimapShown || data.minimapState == MinimapHidden;
            bool compassValid = data.compassState == 0 || data.compassState == CompassShown || data.compassState == CompassHidden;
            bool guideValid = data.guideState == 0 || data.guideState == GuideExpanded || data.guideState == GuideFolded;
            bool motionValid = data.motionState == 0 || data.motionState == MotionRegular || data.motionState == MotionReduced;
            // Files older than v6 never carry the field; whatever is there is ignored, not counted as an error.
            bool lookKnown = data.schemaVersion >= 6 && data.lookSensitivityPercent != 0;
            bool lookValid = !lookKnown || IsLookSensitivityPercent(data.lookSensitivityPercent);
            // Like lookSensitivityPercent, only a v6+ file can carry it; an older file's stray value is ignored, not an error.
            int invertState = data.schemaVersion >= 6 ? data.lookInvertYState : 0;
            bool invertValid = invertState == 0 || invertState == LookInvertYOff || invertState == LookInvertYOn;
            int fov = data.schemaVersion >= 6 ? data.fieldOfViewDegrees : 0;
            bool fovValid = fov == 0 || IsFieldOfView(fov);
            if (fov != 0 && fovValid) FieldOfViewDegrees = fov;
            minimapEnabled = data.minimapState != MinimapHidden;
            compassEnabled = data.compassState != CompassHidden;
            guideFolded = data.guideState == GuideFolded;
            reducedMotion = ReducedMotion = data.motionState == MotionReduced;
            lookSensitivityPercent = LookSensitivityPercent = lookKnown && lookValid ? data.lookSensitivityPercent : LookSensitivityDefaultPercent;
            lookInvertY = LookInvertY = invertState == LookInvertYOn;
            LastLoadStatus = sizeIndex >= 0 && opacityIndex >= 0 && minimapValid && compassValid && guideValid && motionValid && lookValid
                && invertValid && fovValid ? "loaded"
                : sizeIndex >= 0 || opacityIndex >= 0 || data.minimapState != 0 && minimapValid
                    || data.compassState != 0 && compassValid || data.guideState != 0 && guideValid
                    || data.motionState != 0 && motionValid || lookKnown && lookValid
                    || invertState != 0 && invertValid || fov != 0 && fovValid ? "partial" : "invalid";
        }

        // Writes the current presets, minimap, compass and guide fold choices via a temporary file. Returns false (with a short
        // reason) on storage failure.
        public bool TrySave(int hudSizePercent, int panelOpacityPercent, bool minimapEnabled, bool compassEnabled, bool guideFolded,
            out string error)
        {
            return TrySave(hudSizePercent, panelOpacityPercent, minimapEnabled, compassEnabled, guideFolded, ReducedMotion, out error);
        }

        // Same, plus the wrist GPS motion choice.
        public bool TrySave(int hudSizePercent, int panelOpacityPercent, bool minimapEnabled, bool compassEnabled, bool guideFolded,
            bool reducedMotion, out string error)
        {
            return TrySave(hudSizePercent, panelOpacityPercent, minimapEnabled, compassEnabled, guideFolded, reducedMotion,
                LookSensitivityPercent, out error);
        }

        // Same, plus the mouse look sensitivity; a value other than 70, 100 or 140 is written as 100.
        public bool TrySave(int hudSizePercent, int panelOpacityPercent, bool minimapEnabled, bool compassEnabled, bool guideFolded,
            bool reducedMotion, int lookSensitivityPercent, out string error)
        {
            return TrySave(hudSizePercent, panelOpacityPercent, minimapEnabled, compassEnabled, guideFolded, reducedMotion,
                lookSensitivityPercent, LookInvertY, out error);
        }

        // Same, plus "Đảo trục Y".
        public bool TrySave(int hudSizePercent, int panelOpacityPercent, bool minimapEnabled, bool compassEnabled, bool guideFolded,
            bool reducedMotion, int lookSensitivityPercent, bool lookInvertY, out string error)
        {
            return TrySave(hudSizePercent, panelOpacityPercent, minimapEnabled, compassEnabled, guideFolded, reducedMotion,
                lookSensitivityPercent, lookInvertY, FieldOfViewDegrees, out error);
        }

        // Keep the older overloads round-tripping the angle; a bad FOV never invalidates an unrelated choice.
        public bool TrySave(int hudSizePercent, int panelOpacityPercent, bool minimapEnabled, bool compassEnabled, bool guideFolded,
            bool reducedMotion, int lookSensitivityPercent, bool lookInvertY, int fieldOfViewDegrees, out string error)
        {
            if (!IsFieldOfView(fieldOfViewDegrees)) fieldOfViewDegrees = DefaultFieldOfView;
            error = null;
            if (!IsLookSensitivityPercent(lookSensitivityPercent)) lookSensitivityPercent = LookSensitivityDefaultPercent;
            var data = new HudPreferencesData
            {
                schemaVersion = SchemaVersion,
                hudSizePercent = hudSizePercent,
                panelOpacityPercent = panelOpacityPercent,
                minimapState = minimapEnabled ? MinimapShown : MinimapHidden,
                compassState = compassEnabled ? CompassShown : CompassHidden,
                guideState = guideFolded ? GuideFolded : GuideExpanded,
                motionState = reducedMotion ? MotionReduced : MotionRegular,
                lookSensitivityPercent = lookSensitivityPercent,
                lookInvertYState = lookInvertY ? LookInvertYOn : LookInvertYOff,
                fieldOfViewDegrees = fieldOfViewDegrees
            };

            string temp = FilePath + ".tmp";
            try
            {
                Directory.CreateDirectory(directory);
                File.WriteAllText(temp, JsonUtility.ToJson(data, true), new UTF8Encoding(false));
                if (File.Exists(FilePath))
                {
                    File.Replace(temp, FilePath, null);
                }
                else
                {
                    File.Move(temp, FilePath);
                }
                ReducedMotion = reducedMotion;
                LookSensitivityPercent = lookSensitivityPercent;
                LookInvertY = lookInvertY;
                FieldOfViewDegrees = fieldOfViewDegrees;
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException
                || exception is ArgumentException || exception is NotSupportedException
                || exception is PlatformNotSupportedException)
            {
                error = $"{exception.GetType().Name}: {exception.Message}";
                try
                {
                    if (File.Exists(temp)) File.Delete(temp);
                }
                catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException)
                {
                    // A stray temp file is harmless; the settings file itself was not replaced.
                }
                return false;
            }
        }
    }
}
