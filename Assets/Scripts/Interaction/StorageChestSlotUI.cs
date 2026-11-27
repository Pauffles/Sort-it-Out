using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Single recessed slot inside the Minecraft-style Storage Chest UI.
    /// Supports one-way click-to-take and hover feedback.
    /// </summary>
    public class StorageChestSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private UnityEngine.UI.Button slotButton;
        [SerializeField] private UnityEngine.UI.Image iconImage;
        [SerializeField] private UnityEngine.UI.Image categoryBarImage;
        [SerializeField] private UnityEngine.UI.Image hoverHighlightImage;

        private int slotIndex;
        private TrashItemData currentItem;
        private Action<int> onSlotClicked;
        private Action<TrashItemData> onHoverEnter;
        private Action onHoverExit;

        private void Awake()
        {
            if (slotButton != null)
            {
                slotButton.onClick.AddListener(HandleClick);
            }
            if (hoverHighlightImage != null)
            {
                hoverHighlightImage.enabled = false;
            }
        }

        private void OnDestroy()
        {
            if (slotButton != null)
            {
                slotButton.onClick.RemoveListener(HandleClick);
            }
        }

        public void Bind(
            int index,
            TrashItemData item,
            Action<int> clickCallback,
            Action<TrashItemData> hoverEnterCallback,
            Action hoverExitCallback)
        {
            slotIndex = index;
            currentItem = item;
            onSlotClicked = clickCallback;
            onHoverEnter = hoverEnterCallback;
            onHoverExit = hoverExitCallback;

            bool hasItem = item != null;

            if (iconImage != null)
            {
                iconImage.enabled = hasItem && item.icon != null;
                iconImage.sprite = hasItem ? item.icon : null;
                iconImage.preserveAspect = true;
            }

            if (categoryBarImage != null)
            {
                // Keep trash categories hidden during the collection phase
                categoryBarImage.enabled = false;
            }

            if (slotButton != null)
            {
                // Empty slots cannot be clicked or deposited into (take-only rule)
                slotButton.interactable = hasItem;
            }

            if (!hasItem && hoverHighlightImage != null)
            {
                hoverHighlightImage.enabled = false;
            }
        }

        private void HandleClick()
        {
            if (currentItem == null) return;
            onSlotClicked?.Invoke(slotIndex);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (hoverHighlightImage != null)
            {
                hoverHighlightImage.enabled = true;
            }

            if (currentItem != null)
            {
                onHoverEnter?.Invoke(currentItem);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (hoverHighlightImage != null)
            {
                hoverHighlightImage.enabled = false;
            }

            onHoverExit?.Invoke();
        }
    }
}
