using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Minecraft Chest-styled Storage HUD controller.
    /// Displays a 3x9 (27-slot) beveled gray chest grid.
    /// Players can only take trash OUT by clicking filled slots, transferring items directly
    /// into TrashInventoryManager.
    /// </summary>
    public class StorageChestUI : MonoBehaviour
    {
        public static StorageChestUI Instance { get; private set; }
        public static bool IsAnyChestOpen => Instance != null && Instance.IsOpen;
        public static int LastClosedFrame { get; private set; } = -1;

        [Header("UI References")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI itemDetailText;
        [SerializeField] private TextMeshProUGUI footerHintText;
        [SerializeField] private UnityEngine.UI.Button closeButton;
        [SerializeField] private List<StorageChestSlotUI> slots = new List<StorageChestSlotUI>();

        [Header("Optional Audio")]
        [SerializeField] private AudioClip slotClickSfx;

        public StorageChestInteractable ActiveChest { get; private set; }
        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;

        private int openedFrame = -1;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(Close);
            }

            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (Time.frameCount <= openedFrame) return;

            KeyCode closeKey = ActiveChest != null ? ActiveChest.InteractKey : KeyCode.E;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(closeKey))
            {
                Close();
            }
        }

        public void Open(StorageChestInteractable chest)
        {
            if (chest == null) return;

            if (ActiveChest != null && ActiveChest != chest)
            {
                ActiveChest.SetOpenState(false);
            }

            ActiveChest = chest;
            openedFrame = Time.frameCount;

            if (titleText != null)
            {
                titleText.text = string.IsNullOrWhiteSpace(chest.StorageTitle) ? "Storage Chest" : chest.StorageTitle;
            }

            if (footerHintText != null)
            {
                footerHintText.text = $"Click an item to take it  •  [{chest.InteractKey} / Esc] Close";
            }

            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
            }

            SetDefaultDetailText();
            RefreshSlots();
        }

        public void Close()
        {
            LastClosedFrame = Time.frameCount;

            if (ActiveChest != null)
            {
                GameAudioManager.PlaySfx(GameAudioManager.SoundId.FurnitureClose, 0.72f);
                ActiveChest.SetOpenState(false);
                ActiveChest = null;
            }

            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        public void RefreshSlots()
        {
            if (ActiveChest == null) return;

            IReadOnlyList<TrashItemData> stored = ActiveChest.StoredTrash;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null) continue;
                TrashItemData item = (stored != null && i < stored.Count) ? stored[i] : null;
                slots[i].Bind(i, item, HandleSlotClicked, HandleSlotHoverEnter, HandleSlotHoverExit);
            }
        }

        private void HandleSlotClicked(int slotIndex)
        {
            if (ActiveChest == null) return;

            if (ActiveChest.TryTakeItemAt(slotIndex))
            {
                if (slotClickSfx != null)
                {
                    GameAudioManager.PlaySfx(slotClickSfx, GameAudioManager.SoundId.FurnitureTake, 0.75f);
                }

                RefreshSlots();
                SetDefaultDetailText();
            }
            else if (TrashInventoryManager.Instance != null && TrashInventoryManager.Instance.IsCarryFull)
            {
                if (itemDetailText != null)
                {
                    int max = TrashInventoryManager.Instance.MaxCarryCapacity;
                    itemDetailText.text = $"<color=#FF6B6B><b>Carried Full ({max}/{max})!</b> Drop off trash first.</color>";
                }
            }
        }

        private void HandleSlotHoverEnter(TrashItemData item)
        {
            if (itemDetailText == null || item == null) return;
            itemDetailText.text = $"<b>{item.itemName}</b>  •  Click to take";
        }

        private void HandleSlotHoverExit()
        {
            SetDefaultDetailText();
        }

        private void SetDefaultDetailText()
        {
            if (itemDetailText == null) return;

            int remaining = ActiveChest != null ? ActiveChest.GetRemainingItemCount() : 0;
            itemDetailText.text = remaining > 0
                ? $"Items found inside: <b>{remaining}</b> (Click to take)"
                : "<i>Nothing left inside!</i>";
        }
    }
}
