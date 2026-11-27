using TMPro;
using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Displays one collected trash stack inside the player's HUD Inventory bar.
    /// </summary>
    public class InventorySlotUI : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image backgroundImage;
        [SerializeField] private UnityEngine.UI.Image iconImage;
        [SerializeField] private UnityEngine.UI.Image categoryAccentImage;
        [SerializeField] private TextMeshProUGUI countText;
        [SerializeField] private TextMeshProUGUI nameText;

        private static readonly Color EmptySlotColor = new Color(0.14f, 0.16f, 0.20f, 0.72f);
        private static readonly Color FilledSlotColor = new Color(0.20f, 0.23f, 0.28f, 0.94f);

        public void SetEmpty()
        {
            if (backgroundImage != null) backgroundImage.color = EmptySlotColor;
            if (iconImage != null)
            {
                iconImage.enabled = false;
                iconImage.sprite = null;
            }
            if (categoryAccentImage != null) categoryAccentImage.enabled = false;
            if (countText != null) countText.text = "";
            if (nameText != null) nameText.text = "";
        }

        public void SetStack(TrashItemData item, int count)
        {
            if (item == null || count <= 0)
            {
                SetEmpty();
                return;
            }

            if (backgroundImage != null) backgroundImage.color = FilledSlotColor;

            if (iconImage != null)
            {
                iconImage.enabled = item.icon != null;
                iconImage.sprite = item.icon;
                iconImage.preserveAspect = true;
            }

            if (categoryAccentImage != null)
            {
                categoryAccentImage.enabled = true;
                categoryAccentImage.color = item.BinColor;
            }

            if (countText != null)
            {
                countText.text = count > 1 ? $"x{count}" : "";
            }

            if (nameText != null)
            {
                nameText.text = item.itemName;
            }
        }
    }
}
