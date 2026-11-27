using UnityEngine;

namespace SortItOut.Interaction
{
    /// <summary>
    /// The four waste segregation categories used across trash pickups, storage chests,
    /// inventory tracking, and the sorting minigame.
    /// </summary>
    public enum TrashCategory
    {
        Nabubulok,      // Green Bin (Biodegradable)
        DiNabubulok,    // Blue Bin (Non-Biodegradable)
        Recyclable,     // Red Bin (Recyclable)
        SpecialWaste    // Black Bin (Hazardous / Special Waste)
    }

    public static class TrashCategoryUtility
    {
        public static string GetDisplayName(TrashCategory category)
        {
            switch (category)
            {
                case TrashCategory.Nabubulok: return "Nabubulok";
                case TrashCategory.DiNabubulok: return "Di-Nabubulok";
                case TrashCategory.Recyclable: return "Recyclable";
                case TrashCategory.SpecialWaste: return "Special Waste";
                default: return category.ToString();
            }
        }

        public static string GetBinName(TrashCategory category)
        {
            switch (category)
            {
                case TrashCategory.Nabubulok: return "Green Bin";
                case TrashCategory.DiNabubulok: return "Blue Bin";
                case TrashCategory.Recyclable: return "Red Bin";
                case TrashCategory.SpecialWaste: return "Black Bin";
                default: return "Bin";
            }
        }

        public static Color GetBinColor(TrashCategory category)
        {
            switch (category)
            {
                case TrashCategory.Nabubulok: return new Color(0.22f, 0.68f, 0.34f, 1f);     // Green Bin
                case TrashCategory.DiNabubulok: return new Color(0.18f, 0.49f, 0.84f, 1f);   // Blue Bin
                case TrashCategory.Recyclable: return new Color(0.85f, 0.26f, 0.26f, 1f);    // Red Bin
                case TrashCategory.SpecialWaste: return new Color(0.18f, 0.20f, 0.24f, 1f);  // Black Bin
                default: return Color.gray;
            }
        }
    }
}
