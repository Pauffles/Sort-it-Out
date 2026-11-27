using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// ScriptableObject representing a single collectible trash item.
    /// Assign these assets to SparkleTrashPickup prefabs or StorageChestInteractable lists.
    /// </summary>
    [CreateAssetMenu(fileName = "NewTrashItem", menuName = "Sort It Out/Trash Item Data", order = 1)]
    public class TrashItemData : ScriptableObject
    {
        [Header("Trash Details")]
        public string itemName = "Trash Item";
        public TrashCategory category = TrashCategory.Recyclable;
        public Sprite icon;

        [TextArea(2, 4)]
        public string description = "";

        public string CategoryDisplayName => TrashCategoryUtility.GetDisplayName(category);
        public string BinName => TrashCategoryUtility.GetBinName(category);
        public Color BinColor => TrashCategoryUtility.GetBinColor(category);
    }
}
