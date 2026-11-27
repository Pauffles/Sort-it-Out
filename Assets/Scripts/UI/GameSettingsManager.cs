using System;
using System.Collections.Generic;
using UnityEngine;

namespace SortItOut.Interaction
{
    public enum KeybindAction
    {
        MoveUp,
        MoveDown,
        MoveLeft,
        MoveRight,
        Interact
    }

    public struct ResolutionOption
    {
        public int Width;
        public int Height;

        public ResolutionOption(int width, int height)
        {
            Width = width;
            Height = height;
        }

        public string Label => $"{Width} x {Height}";
    }

    /// <summary>
    /// Persistent PlayerPrefs settings manager for Screen Size (Resolution + Fullscreen),
    /// Master Volume, and Rebindable Movement + Interact keys.
    /// Automatically loads and applies saved settings before the first scene starts.
    /// </summary>
    public static class GameSettingsManager
    {
        private const string PrefVolume = "SortItOut_Settings_MasterVolume";
        private const string PrefFullscreen = "SortItOut_Settings_Fullscreen";
        private const string PrefResWidth = "SortItOut_Settings_ResWidth";
        private const string PrefResHeight = "SortItOut_Settings_ResHeight";
        private const string PrefKeyMoveUp = "SortItOut_Key_MoveUp";
        private const string PrefKeyMoveDown = "SortItOut_Key_MoveDown";
        private const string PrefKeyMoveLeft = "SortItOut_Key_MoveLeft";
        private const string PrefKeyMoveRight = "SortItOut_Key_MoveRight";
        private const string PrefKeyInteract = "SortItOut_Key_Interact";

        private static bool initialized;
        private static float masterVolume = 1f;
        private static bool isFullscreen = true;
        private static int resWidth = 1920;
        private static int resHeight = 1080;

        private static KeyCode moveUpKey = KeyCode.W;
        private static KeyCode moveDownKey = KeyCode.S;
        private static KeyCode moveLeftKey = KeyCode.A;
        private static KeyCode moveRightKey = KeyCode.D;
        private static KeyCode interactKey = KeyCode.E;

        public static event Action OnSettingsChanged;

        public static float MasterVolume { get { EnsureLoaded(); return masterVolume; } }
        public static bool IsFullscreen { get { EnsureLoaded(); return isFullscreen; } }
        public static int ResolutionWidth { get { EnsureLoaded(); return resWidth; } }
        public static int ResolutionHeight { get { EnsureLoaded(); return resHeight; } }

        public static KeyCode MoveUpKey { get { EnsureLoaded(); return moveUpKey; } }
        public static KeyCode MoveDownKey { get { EnsureLoaded(); return moveDownKey; } }
        public static KeyCode MoveLeftKey { get { EnsureLoaded(); return moveLeftKey; } }
        public static KeyCode MoveRightKey { get { EnsureLoaded(); return moveRightKey; } }
        public static KeyCode InteractKey { get { EnsureLoaded(); return interactKey; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnStartup()
        {
            EnsureLoaded();
            ApplyAudioAndDisplay();
        }

        public static void EnsureLoaded()
        {
            if (initialized) return;
            initialized = true;

            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefVolume, 1f));
            isFullscreen = PlayerPrefs.GetInt(PrefFullscreen, Screen.fullScreen ? 1 : 0) == 1;

            int defaultW = Screen.currentResolution.width > 0 ? Screen.currentResolution.width : 1920;
            int defaultH = Screen.currentResolution.height > 0 ? Screen.currentResolution.height : 1080;
            resWidth = PlayerPrefs.GetInt(PrefResWidth, defaultW);
            resHeight = PlayerPrefs.GetInt(PrefResHeight, defaultH);

            moveUpKey = LoadKey(PrefKeyMoveUp, KeyCode.W);
            moveDownKey = LoadKey(PrefKeyMoveDown, KeyCode.S);
            moveLeftKey = LoadKey(PrefKeyMoveLeft, KeyCode.A);
            moveRightKey = LoadKey(PrefKeyMoveRight, KeyCode.D);
            interactKey = LoadKey(PrefKeyInteract, KeyCode.E);
        }

        private static KeyCode LoadKey(string prefKey, KeyCode fallback)
        {
            int raw = PlayerPrefs.GetInt(prefKey, (int)fallback);
            return Enum.IsDefined(typeof(KeyCode), raw) && raw != (int)KeyCode.None
                ? (KeyCode)raw
                : fallback;
        }

        public static List<ResolutionOption> GetAvailableResolutions()
        {
            List<ResolutionOption> options = new List<ResolutionOption>
            {
                new ResolutionOption(1280, 720),
                new ResolutionOption(1366, 768),
                new ResolutionOption(1600, 900),
                new ResolutionOption(1920, 1080),
                new ResolutionOption(2560, 1440)
            };

            Resolution current = Screen.currentResolution;
            if (current.width >= 800 && current.height >= 600 &&
                !options.Exists(o => o.Width == current.width && o.Height == current.height))
            {
                options.Add(new ResolutionOption(current.width, current.height));
                options.Sort((a, b) => a.Width != b.Width ? a.Width.CompareTo(b.Width) : a.Height.CompareTo(b.Height));
            }

            return options;
        }

        public static int GetCurrentResolutionIndex(List<ResolutionOption> options)
        {
            EnsureLoaded();
            for (int i = 0; i < options.Count; i++)
            {
                if (options[i].Width == resWidth && options[i].Height == resHeight)
                    return i;
            }
            // Fallback to 1920x1080 or last option
            int idx1080 = options.FindIndex(o => o.Width == 1920 && o.Height == 1080);
            return idx1080 >= 0 ? idx1080 : Mathf.Max(0, options.Count - 1);
        }

        public static void SetMasterVolume(float volume)
        {
            EnsureLoaded();
            masterVolume = Mathf.Clamp01(volume);
            AudioListener.volume = masterVolume;
            PlayerPrefs.SetFloat(PrefVolume, masterVolume);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static void SetScreenSettings(int width, int height, bool fullscreen)
        {
            EnsureLoaded();
            resWidth = Mathf.Max(640, width);
            resHeight = Mathf.Max(480, height);
            isFullscreen = fullscreen;

            Screen.SetResolution(resWidth, resHeight, isFullscreen);
            PlayerPrefs.SetInt(PrefResWidth, resWidth);
            PlayerPrefs.SetInt(PrefResHeight, resHeight);
            PlayerPrefs.SetInt(PrefFullscreen, isFullscreen ? 1 : 0);
            PlayerPrefs.Save();
            OnSettingsChanged?.Invoke();
        }

        public static KeyCode GetKeybind(KeybindAction action)
        {
            EnsureLoaded();
            switch (action)
            {
                case KeybindAction.MoveUp: return moveUpKey;
                case KeybindAction.MoveDown: return moveDownKey;
                case KeybindAction.MoveLeft: return moveLeftKey;
                case KeybindAction.MoveRight: return moveRightKey;
                case KeybindAction.Interact: return interactKey;
                default: return KeyCode.None;
            }
        }

        public static void SetKeybind(KeybindAction action, KeyCode newKey)
        {
            EnsureLoaded();
            if (newKey == KeyCode.None || newKey == KeyCode.Escape) return;

            // If another action already uses newKey, cleanly swap it with the current action's old key
            KeyCode oldKey = GetKeybind(action);
            foreach (KeybindAction other in Enum.GetValues(typeof(KeybindAction)))
            {
                if (other == action) continue;
                if (GetKeybind(other) == newKey)
                {
                    AssignKeyInternal(other, oldKey);
                }
            }

            AssignKeyInternal(action, newKey);
            SaveAllKeybinds();
            OnSettingsChanged?.Invoke();
        }

        private static void AssignKeyInternal(KeybindAction action, KeyCode key)
        {
            switch (action)
            {
                case KeybindAction.MoveUp: moveUpKey = key; break;
                case KeybindAction.MoveDown: moveDownKey = key; break;
                case KeybindAction.MoveLeft: moveLeftKey = key; break;
                case KeybindAction.MoveRight: moveRightKey = key; break;
                case KeybindAction.Interact: interactKey = key; break;
            }
        }

        private static void SaveAllKeybinds()
        {
            PlayerPrefs.SetInt(PrefKeyMoveUp, (int)moveUpKey);
            PlayerPrefs.SetInt(PrefKeyMoveDown, (int)moveDownKey);
            PlayerPrefs.SetInt(PrefKeyMoveLeft, (int)moveLeftKey);
            PlayerPrefs.SetInt(PrefKeyMoveRight, (int)moveRightKey);
            PlayerPrefs.SetInt(PrefKeyInteract, (int)interactKey);
            PlayerPrefs.Save();
        }

        public static void ResetToDefaults()
        {
            initialized = true;
            masterVolume = 1f;
            isFullscreen = true;
            resWidth = 1920;
            resHeight = 1080;
            moveUpKey = KeyCode.W;
            moveDownKey = KeyCode.S;
            moveLeftKey = KeyCode.A;
            moveRightKey = KeyCode.D;
            interactKey = KeyCode.E;

            PlayerPrefs.SetFloat(PrefVolume, masterVolume);
            PlayerPrefs.SetInt(PrefFullscreen, 1);
            PlayerPrefs.SetInt(PrefResWidth, resWidth);
            PlayerPrefs.SetInt(PrefResHeight, resHeight);
            SaveAllKeybinds();
            ApplyAudioAndDisplay();
            OnSettingsChanged?.Invoke();
        }

        public static void ApplyAudioAndDisplay()
        {
            AudioListener.volume = masterVolume;
            if (resWidth >= 640 && resHeight >= 480)
            {
                Screen.SetResolution(resWidth, resHeight, isFullscreen);
            }
        }
    }
}
