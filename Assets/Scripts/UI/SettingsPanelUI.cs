using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Full Settings UI Panel supporting:
    /// - Screen Size (Resolution TMP_Dropdown + Fullscreen Toggle)
    /// - Master Volume Slider (with live percentage readout)
    /// - Keybinds rebinding for Movement keys (W/A/S/D) and Interact key (default E)
    /// - Automatic PlayerPrefs persistence across scenes and sessions
    /// </summary>
    public class SettingsPanelUI : MonoBehaviour
    {
        [Header("Display Controls")]
        [SerializeField] private TMP_Dropdown resolutionDropdown;
        [SerializeField] private UnityEngine.UI.Toggle fullscreenToggle;

        [Header("Audio Controls")]
        [SerializeField] private UnityEngine.UI.Slider volumeSlider;
        [SerializeField] private TextMeshProUGUI volumeValueText;

        [Header("Keybind Controls")]
        [SerializeField] private List<KeybindRebindButton> keybindButtons = new List<KeybindRebindButton>();
        [SerializeField] private TextMeshProUGUI rebindStatusText;

        [Header("Footer Buttons")]
        [SerializeField] private UnityEngine.UI.Button resetDefaultsButton;
        [SerializeField] private UnityEngine.UI.Button backButton;

        private List<ResolutionOption> resolutions = new List<ResolutionOption>();
        private KeybindRebindButton activeRebindButton;
        private bool suppressingCallbacks;
        private Action onBackCallback;

        public bool IsListeningForKeybind => activeRebindButton != null;
        public int LastCancelledFrame { get; private set; } = -1;

        private static readonly KeyCode[] AllKeyCodes = (KeyCode[])Enum.GetValues(typeof(KeyCode));

        private void Awake()
        {
            if (resolutionDropdown != null) resolutionDropdown.onValueChanged.AddListener(HandleResolutionChanged);
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(HandleFullscreenChanged);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(HandleVolumeChanged);
            if (resetDefaultsButton != null) resetDefaultsButton.onClick.AddListener(HandleResetDefaults);
            if (backButton != null) backButton.onClick.AddListener(HandleBackClicked);
        }

        private void OnDestroy()
        {
            if (resolutionDropdown != null) resolutionDropdown.onValueChanged.RemoveListener(HandleResolutionChanged);
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.RemoveListener(HandleFullscreenChanged);
            if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(HandleVolumeChanged);
            if (resetDefaultsButton != null) resetDefaultsButton.onClick.RemoveListener(HandleResetDefaults);
            if (backButton != null) backButton.onClick.RemoveListener(HandleBackClicked);
        }

        private void OnEnable()
        {
            RefreshFromSavedSettings();
        }

        private void OnDisable()
        {
            CancelRebind();
        }

        public void Initialize(Action backCallback)
        {
            onBackCallback = backCallback;
            foreach (KeybindRebindButton btn in keybindButtons)
            {
                if (btn != null) btn.Bind(StartRebinding);
            }
            RefreshFromSavedSettings();
        }

        public void RefreshFromSavedSettings()
        {
            GameSettingsManager.EnsureLoaded();
            suppressingCallbacks = true;

            resolutions = GameSettingsManager.GetAvailableResolutions();
            if (resolutionDropdown != null)
            {
                resolutionDropdown.ClearOptions();
                List<string> labels = new List<string>(resolutions.Count);
                for (int i = 0; i < resolutions.Count; i++) labels.Add(resolutions[i].Label);
                resolutionDropdown.AddOptions(labels);
                resolutionDropdown.value = GameSettingsManager.GetCurrentResolutionIndex(resolutions);
                resolutionDropdown.RefreshShownValue();
            }

            if (fullscreenToggle != null)
            {
                fullscreenToggle.isOn = GameSettingsManager.IsFullscreen;
            }

            if (volumeSlider != null)
            {
                volumeSlider.minValue = 0f;
                volumeSlider.maxValue = 1f;
                volumeSlider.value = GameSettingsManager.MasterVolume;
            }

            UpdateVolumeLabel(GameSettingsManager.MasterVolume);
            RefreshAllKeybindButtons();
            SetStatusText("All settings save automatically to PlayerPrefs.");

            suppressingCallbacks = false;
        }

        private void Update()
        {
            if (activeRebindButton == null) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                LastCancelledFrame = Time.frameCount;
                CancelRebind();
                SetStatusText("Keybind change cancelled.");
                return;
            }

            if (!Input.anyKeyDown) return;

            for (int i = 0; i < AllKeyCodes.Length; i++)
            {
                KeyCode code = AllKeyCodes[i];
                if (code == KeyCode.None || code == KeyCode.Escape) continue;
                // Ignore mouse clicks so clicking UI buttons doesn't bind Mouse0
                if (code >= KeyCode.Mouse0 && code <= KeyCode.Mouse6) continue;

                if (Input.GetKeyDown(code))
                {
                    KeybindAction action = activeRebindButton.Action;
                    GameSettingsManager.SetKeybind(action, code);
                    activeRebindButton = null;
                    RefreshAllKeybindButtons();
                    SetStatusText($"Bound {action} to [{code}] (Saved).");
                    break;
                }
            }
        }

        private void StartRebinding(KeybindRebindButton button)
        {
            activeRebindButton = button;
            RefreshAllKeybindButtons();
            SetStatusText($"Listening for {button.Action}... Press any keyboard key (Esc to cancel).");
        }

        private void CancelRebind()
        {
            activeRebindButton = null;
            RefreshAllKeybindButtons();
        }

        private void RefreshAllKeybindButtons()
        {
            foreach (KeybindRebindButton btn in keybindButtons)
            {
                if (btn == null) continue;
                btn.RefreshDisplay(btn == activeRebindButton);
            }
        }

        private void HandleResolutionChanged(int index)
        {
            if (suppressingCallbacks || index < 0 || index >= resolutions.Count) return;
            ResolutionOption opt = resolutions[index];
            GameSettingsManager.SetScreenSettings(opt.Width, opt.Height, GameSettingsManager.IsFullscreen);
            SetStatusText($"Screen Size set to {opt.Label} (Saved).");
        }

        private void HandleFullscreenChanged(bool isFull)
        {
            if (suppressingCallbacks) return;
            GameSettingsManager.SetScreenSettings(GameSettingsManager.ResolutionWidth, GameSettingsManager.ResolutionHeight, isFull);
            SetStatusText(isFull ? "Fullscreen enabled (Saved)." : "Windowed mode enabled (Saved).");
        }

        private void HandleVolumeChanged(float val)
        {
            UpdateVolumeLabel(val);
            if (suppressingCallbacks) return;
            GameSettingsManager.SetMasterVolume(val);
        }

        private void UpdateVolumeLabel(float val)
        {
            if (volumeValueText != null)
            {
                volumeValueText.text = $"{Mathf.RoundToInt(val * 100f)}%";
            }
        }

        private void HandleResetDefaults()
        {
            CancelRebind();
            GameSettingsManager.ResetToDefaults();
            RefreshFromSavedSettings();
            SetStatusText("Restored default settings (W/A/S/D, Interact: E, 100% Volume).");
        }

        private void HandleBackClicked()
        {
            CancelRebind();
            PlayerPrefs.Save();
            onBackCallback?.Invoke();
        }

        private void SetStatusText(string message)
        {
            if (rebindStatusText != null)
            {
                rebindStatusText.text = message;
            }
        }
    }
}
