using System;
using TMPro;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Interactive button representing one rebindable keybind row in the Settings panel.
    /// </summary>
    public class KeybindRebindButton : MonoBehaviour
    {
        [SerializeField] private KeybindAction action;
        [SerializeField] private UnityEngine.UI.Button rebindButton;
        [SerializeField] private UnityEngine.UI.Image buttonBackground;
        [SerializeField] private TextMeshProUGUI keyLabelText;

        public KeybindAction Action => action;

        private Action<KeybindRebindButton> onClickRequest;
        private static readonly Color NormalBg = new Color(0.20f, 0.24f, 0.30f, 1f);
        private static readonly Color ListeningBg = new Color(0.86f, 0.58f, 0.14f, 1f);

        private void Awake()
        {
            if (rebindButton != null)
            {
                rebindButton.onClick.AddListener(HandleClicked);
            }
        }

        private void OnDestroy()
        {
            if (rebindButton != null)
            {
                rebindButton.onClick.RemoveListener(HandleClicked);
            }
        }

        public void Bind(Action<KeybindRebindButton> clickCallback)
        {
            onClickRequest = clickCallback;
            RefreshDisplay(false);
        }

        public void RefreshDisplay(bool isListening)
        {
            if (buttonBackground != null)
            {
                buttonBackground.color = isListening ? ListeningBg : NormalBg;
            }

            if (keyLabelText != null)
            {
                if (isListening)
                {
                    keyLabelText.text = "Press key...";
                    keyLabelText.color = new Color(0.10f, 0.10f, 0.12f, 1f);
                }
                else
                {
                    keyLabelText.text = GameSettingsManager.GetKeybind(action).ToString();
                    keyLabelText.color = Color.white;
                }
            }
        }

        private void HandleClicked()
        {
            onClickRequest?.Invoke(this);
        }
    }
}
