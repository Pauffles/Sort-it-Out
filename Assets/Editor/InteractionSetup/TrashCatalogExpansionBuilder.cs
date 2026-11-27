using System.Collections.Generic;
using System.IO;
using SortItOut.Interaction;
using UnityEditor;
using UnityEngine;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Expands the Trash Data System from 5 items per category (20 total)
    /// to 10 items per category (40 unique TrashItemData ScriptableObjects total):
    /// - Nabubulok (Green Bin): +5 -> 10 items
    /// - Di-Nabubulok (Blue Bin): +5 -> 10 items
    /// - Recyclable (Red Bin): +5 -> 10 items
    /// - Special Waste (Black Bin): +5 -> 10 items
    /// Generates crisp 24x24 pixel-art icons for all 20 new items in Assets/Interaction/Sprites/TrashExpanded/.
    /// </summary>
    public static class TrashCatalogExpansionBuilder
    {
        public const string TrashAssetRoot = "Assets/ScriptableObjects/Trash";
        public const string ExpandedSpriteFolder = "Assets/Interaction/Sprites/TrashExpanded";

        private static readonly Color32 Ink = new Color32(40, 30, 26, 255);
        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        private struct NewTrashDef
        {
            public string FileName;
            public string DisplayName;
            public TrashCategory Category;
            public string FolderName;
            public string IconKey;
            public string Description;

            public NewTrashDef(string fileName, string displayName, TrashCategory cat, string folder, string iconKey, string desc)
            {
                FileName = fileName;
                DisplayName = displayName;
                Category = cat;
                FolderName = folder;
                IconKey = iconKey;
                Description = desc;
            }
        }

        [MenuItem("Tools/Sort It Out/Expand Trash Catalog (10 Per Category = 40 Items)")]
        public static void Ensure40TrashItems()
        {
            Dictionary<string, Sprite> icons = GenerateExpandedTrashIcons();

            NewTrashDef[] newDefs =
            {
                // ---- NABUBULOK (Green Bin) +5 -> 10 total ----
                new NewTrashDef("AppleCore", "Apple Core", TrashCategory.Nabubulok, "Nabubulok", "icon_apple_core", "Bitten fruit core that decomposes naturally in compost."),
                new NewTrashDef("Eggshells", "Eggshells", TrashCategory.Nabubulok, "Nabubulok", "icon_eggshells", "Crushed kitchen eggshells rich in organic calcium."),
                new NewTrashDef("VegetablePeels", "Vegetable Peels", TrashCategory.Nabubulok, "Nabubulok", "icon_veggie_peels", "Carrot and potato kitchen scraps for biodegradable composting."),
                new NewTrashDef("TeaBag", "Used Tea Bag", TrashCategory.Nabubulok, "Nabubulok", "icon_tea_bag", "Steeped organic tea leaves that break down quickly."),
                new NewTrashDef("BreadCrust", "Stale Bread", TrashCategory.Nabubulok, "Nabubulok", "icon_stale_bread", "Leftover bread slices belonging in the biodegradable green bin."),

                // ---- DI-NABUBULOK (Blue Bin) +5 -> 10 total ----
                new NewTrashDef("ChipBag", "Foil Chip Bag", TrashCategory.DiNabubulok, "DiNabubulok", "icon_chip_bag", "Multi-layer foil snack pouch that cannot be recycled."),
                new NewTrashDef("PlasticStraw", "Plastic Straw", TrashCategory.DiNabubulok, "DiNabubulok", "icon_plastic_straw", "Single-use drinking straw categorized as residual non-biodegradable waste."),
                new NewTrashDef("ToothpasteTube", "Toothpaste Tube", TrashCategory.DiNabubulok, "DiNabubulok", "icon_toothpaste_tube", "Empty layered plastic-foil tube for residual non-biodegradable waste."),
                new NewTrashDef("RubberSlipper", "Worn Rubber Slipper", TrashCategory.DiNabubulok, "DiNabubulok", "icon_rubber_slipper", "Snapped synthetic rubber flip-flop that does not biodegrade."),
                new NewTrashDef("DisposableMask", "Used Face Mask", TrashCategory.DiNabubulok, "DiNabubulok", "icon_face_mask", "Single-use non-woven surgical mask for residual waste disposal."),

                // ---- RECYCLABLE (Red Bin) +5 -> 10 total ----
                new NewTrashDef("Newspaper", "Old Newspaper", TrashCategory.Recyclable, "Recyclable", "icon_newspaper", "Clean folded newspapers ready for paper pulping and recycling."),
                new NewTrashDef("AluminumCan", "Soda Can", TrashCategory.Recyclable, "Recyclable", "icon_soda_can", "Empty aluminum beverage can that recycles infinitely."),
                new NewTrashDef("MilkCarton", "Milk Carton", TrashCategory.Recyclable, "Recyclable", "icon_milk_carton", "Rinsed beverage paperboard carton sorted for recycling."),
                new NewTrashDef("OfficePaper", "Scrap Office Paper", TrashCategory.Recyclable, "Recyclable", "icon_office_paper", "Stack of clean printed sheets ready for paper recycling."),
                new NewTrashDef("PlasticJug", "Plastic Milk Jug", TrashCategory.Recyclable, "Recyclable", "icon_plastic_jug", "HDPE handled plastic jug that belongs in the recyclable red bin."),

                // ---- SPECIAL WASTE (Black Bin) +5 -> 10 total ----
                new NewTrashDef("AerosolSprayCan", "Aerosol Spray Can", TrashCategory.SpecialWaste, "SpecialWaste", "icon_aerosol_can", "Pressurized chemical spray canister requiring hazardous disposal."),
                new NewTrashDef("BleachBottle", "Bleach Bottle", TrashCategory.SpecialWaste, "SpecialWaste", "icon_bleach_bottle", "Corrosive household chemical container for special waste handling."),
                new NewTrashDef("OldSmartphone", "Broken Smartphone", TrashCategory.SpecialWaste, "SpecialWaste", "icon_broken_phone", "Cracked e-waste mobile phone containing lithium batteries and metals."),
                new NewTrashDef("MotorOilBottle", "Used Motor Oil", TrashCategory.SpecialWaste, "SpecialWaste", "icon_motor_oil", "Toxic automotive lubricant bottle classified as hazardous special waste."),
                new NewTrashDef("UsedSyringe", "Medical Syringe", TrashCategory.SpecialWaste, "SpecialWaste", "icon_syringe", "Sharps healthcare waste that must be isolated in the special waste bin.")
            };

            for (int i = 0; i < newDefs.Length; i++)
            {
                NewTrashDef def = newDefs[i];
                string folder = TrashAssetRoot + "/" + def.FolderName;
                Directory.CreateDirectory(folder);

                string assetPath = folder + "/" + def.FileName + ".asset";
                TrashItemData item = AssetDatabase.LoadAssetAtPath<TrashItemData>(assetPath);
                if (item == null)
                {
                    item = ScriptableObject.CreateInstance<TrashItemData>();
                    AssetDatabase.CreateAsset(item, assetPath);
                }

                item.itemName = def.DisplayName;
                item.category = def.Category;
                item.description = def.Description;
                if (icons.TryGetValue(def.IconKey, out Sprite sp) && sp != null)
                {
                    item.icon = sp;
                }
                EditorUtility.SetDirty(item);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Dictionary<TrashCategory, List<TrashItemData>> allByCat = LoadAllTrashByCategory();
            Debug.Log($"[TrashCatalogExpansionBuilder] Trash catalog ready! Nabubulok={allByCat[TrashCategory.Nabubulok].Count}, DiNabubulok={allByCat[TrashCategory.DiNabubulok].Count}, Recyclable={allByCat[TrashCategory.Recyclable].Count}, SpecialWaste={allByCat[TrashCategory.SpecialWaste].Count}");
        }

        public static Dictionary<TrashCategory, List<TrashItemData>> LoadAllTrashByCategory()
        {
            Dictionary<TrashCategory, List<TrashItemData>> map = new Dictionary<TrashCategory, List<TrashItemData>>
            {
                { TrashCategory.Nabubulok, new List<TrashItemData>() },
                { TrashCategory.DiNabubulok, new List<TrashItemData>() },
                { TrashCategory.Recyclable, new List<TrashItemData>() },
                { TrashCategory.SpecialWaste, new List<TrashItemData>() }
            };

            string[] guids = AssetDatabase.FindAssets("t:TrashItemData", new[] { TrashAssetRoot });
            List<string> paths = new List<string>(guids.Length);
            for (int i = 0; i < guids.Length; i++)
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guids[i]));
            }
            paths.Sort(System.StringComparer.Ordinal);

            for (int i = 0; i < paths.Count; i++)
            {
                TrashItemData data = AssetDatabase.LoadAssetAtPath<TrashItemData>(paths[i]);
                if (data != null && map.ContainsKey(data.category))
                {
                    map[data.category].Add(data);
                }
            }
            return map;
        }

        /// <summary>
        /// Builds a balanced, deterministic list of exactly <paramref name="count"/> TrashItemData items
        /// cycling evenly across all 4 categories and all 10 items in each category.
        /// </summary>
        public static List<TrashItemData> BuildBalancedTrashPool(int count, int seedOffset)
        {
            Dictionary<TrashCategory, List<TrashItemData>> byCat = LoadAllTrashByCategory();
            TrashCategory[] order =
            {
                TrashCategory.Nabubulok,
                TrashCategory.DiNabubulok,
                TrashCategory.Recyclable,
                TrashCategory.SpecialWaste
            };

            List<TrashItemData> result = new List<TrashItemData>(count);
            int[] catCursor = { seedOffset, seedOffset + 2, seedOffset + 4, seedOffset + 6 };

            for (int i = 0; i < count; i++)
            {
                int cIdx = i % 4;
                List<TrashItemData> list = byCat[order[cIdx]];
                if (list.Count == 0) continue;

                TrashItemData picked = list[catCursor[cIdx] % list.Count];
                catCursor[cIdx]++;
                result.Add(picked);
            }

            return result;
        }

        // =========================================================================
        // 20 NEW 24x24 PIXEL-ART TRASH ITEM ICONS
        // =========================================================================

        private static Dictionary<string, Sprite> GenerateExpandedTrashIcons()
        {
            Directory.CreateDirectory(ExpandedSpriteFolder);
            List<string> paths = new List<string>();

            // Nabubulok (+5)
            Save("icon_apple_core", MakeAppleCore(), paths);
            Save("icon_eggshells", MakeEggshells(), paths);
            Save("icon_veggie_peels", MakeVeggiePeels(), paths);
            Save("icon_tea_bag", MakeTeaBag(), paths);
            Save("icon_stale_bread", MakeStaleBread(), paths);

            // Di-Nabubulok (+5)
            Save("icon_chip_bag", MakeChipBag(), paths);
            Save("icon_plastic_straw", MakePlasticStraw(), paths);
            Save("icon_toothpaste_tube", MakeToothpasteTube(), paths);
            Save("icon_rubber_slipper", MakeRubberSlipper(), paths);
            Save("icon_face_mask", MakeFaceMask(), paths);

            // Recyclable (+5)
            Save("icon_newspaper", MakeNewspaper(), paths);
            Save("icon_soda_can", MakeSodaCan(), paths);
            Save("icon_milk_carton", MakeMilkCarton(), paths);
            Save("icon_office_paper", MakeOfficePaper(), paths);
            Save("icon_plastic_jug", MakePlasticJug(), paths);

            // Special Waste (+5)
            Save("icon_aerosol_can", MakeAerosolCan(), paths);
            Save("icon_bleach_bottle", MakeBleachBottle(), paths);
            Save("icon_broken_phone", MakeBrokenPhone(), paths);
            Save("icon_motor_oil", MakeMotorOil(), paths);
            Save("icon_syringe", MakeSyringe(), paths);

            AssetDatabase.Refresh();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string p in paths) ConfigureIcon(p);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            Dictionary<string, Sprite> map = new Dictionary<string, Sprite>();
            foreach (string p in paths)
            {
                Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (sp != null) map[Path.GetFileNameWithoutExtension(p)] = sp;
            }
            return map;
        }

        // --- Nabubulok Icons ---
        private static Texture2D MakeAppleCore()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 11, 18, 2, 4, new Color32(118, 72, 42, 255)); // stem
            Rect(t, 13, 19, 4, 2, new Color32(72, 162, 68, 255)); // leaf
            Rect(t, 7, 15, 10, 4, new Color32(214, 58, 52, 255));  // red top
            Rect(t, 7, 4, 10, 4, new Color32(214, 58, 52, 255));   // red bottom
            Rect(t, 10, 8, 4, 7, new Color32(246, 232, 186, 255)); // eaten core
            Rect(t, 11, 10, 1, 2, Ink);
            Rect(t, 13, 11, 1, 2, Ink);
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeEggshells()
        {
            Texture2D t = NewTex(24, 24);
            Circle(t, 9, 9, 5, new Color32(244, 232, 206, 255));
            Circle(t, 15, 11, 5, new Color32(236, 218, 188, 255));
            Rect(t, 6, 11, 12, 4, Clear);
            Rect(t, 8, 10, 2, 2, new Color32(244, 232, 206, 255));
            Rect(t, 14, 12, 2, 2, new Color32(236, 218, 188, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeVeggiePeels()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 5, 6, 4, 12, new Color32(236, 126, 46, 255));  // carrot peel
            Rect(t, 9, 9, 3, 10, new Color32(218, 104, 34, 255));
            Rect(t, 12, 5, 5, 11, new Color32(84, 168, 72, 255));  // leafy scrap
            Rect(t, 15, 9, 4, 8, new Color32(158, 114, 68, 255));  // potato skin
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeTeaBag()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 6, 4, 11, 12, new Color32(204, 174, 132, 255));
            Rect(t, 8, 6, 7, 7, new Color32(126, 86, 52, 255));
            Rect(t, 11, 16, 1, 5, new Color32(228, 224, 214, 255));
            Rect(t, 12, 20, 4, 1, new Color32(228, 224, 214, 255));
            Rect(t, 15, 16, 4, 4, new Color32(86, 174, 88, 255)); // tea tag
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeStaleBread()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 5, 5, 14, 12, new Color32(184, 122, 62, 255));
            Rect(t, 4, 13, 16, 6, new Color32(184, 122, 62, 255));
            Rect(t, 7, 7, 10, 10, new Color32(238, 218, 174, 255));
            Rect(t, 9, 10, 3, 3, new Color32(114, 164, 92, 255)); // stale mold spot
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        // --- Di-Nabubulok Icons ---
        private static Texture2D MakeChipBag()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 6, 4, 12, 16, new Color32(222, 64, 58, 255));
            Rect(t, 5, 18, 14, 3, new Color32(198, 206, 216, 255)); // foil crimp top
            Rect(t, 5, 3, 14, 3, new Color32(198, 206, 216, 255));  // foil crimp bot
            Circle(t, 12, 12, 3, new Color32(248, 212, 68, 255));  // chip emblem
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakePlasticStraw()
        {
            Texture2D t = NewTex(24, 24);
            for (int i = 0; i < 13; i++)
            {
                Color32 c = (i % 3 == 0) ? Color.white : new Color32(236, 78, 126, 255);
                Rect(t, 9, 4 + i, 3, 1, c);
            }
            for (int i = 0; i < 6; i++)
            {
                Color32 c = (i % 2 == 0) ? Color.white : new Color32(236, 78, 126, 255);
                Rect(t, 10 + i, 16 + (i / 2), 2, 3, c);
            }
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeToothpasteTube()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 4, 9, 13, 7, new Color32(72, 168, 224, 255));
            Rect(t, 6, 11, 9, 3, Color.white);
            Rect(t, 17, 10, 3, 5, new Color32(236, 240, 246, 255)); // cap
            Rect(t, 3, 8, 2, 9, new Color32(198, 206, 216, 255));   // crimped end
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeRubberSlipper()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 7, 4, 10, 16, new Color32(58, 134, 214, 255));
            Rect(t, 8, 3, 8, 18, new Color32(74, 152, 232, 255));
            Rect(t, 8, 13, 8, 2, new Color32(246, 216, 68, 255)); // strap V
            Rect(t, 11, 15, 2, 4, new Color32(246, 216, 68, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeFaceMask()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 6, 7, 12, 10, new Color32(148, 214, 242, 255));
            Rect(t, 6, 10, 12, 1, new Color32(106, 178, 214, 255));
            Rect(t, 6, 13, 12, 1, new Color32(106, 178, 214, 255));
            // Ear loops
            Rect(t, 3, 8, 3, 1, Color.white); Rect(t, 3, 15, 3, 1, Color.white); Rect(t, 3, 8, 1, 8, Color.white);
            Rect(t, 18, 8, 3, 1, Color.white); Rect(t, 18, 15, 3, 1, Color.white); Rect(t, 20, 8, 1, 8, Color.white);
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        // --- Recyclable Icons ---
        private static Texture2D MakeNewspaper()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 4, 5, 16, 14, new Color32(226, 224, 214, 255));
            Rect(t, 6, 15, 12, 2, new Color32(74, 78, 86, 255)); // masthead
            Rect(t, 6, 8, 5, 5, new Color32(138, 148, 162, 255)); // photo
            Rect(t, 12, 12, 6, 1, new Color32(114, 118, 126, 255));
            Rect(t, 12, 9, 6, 1, new Color32(114, 118, 126, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeSodaCan()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 7, 5, 10, 14, new Color32(214, 46, 52, 255));
            Rect(t, 8, 19, 8, 2, new Color32(204, 210, 218, 255));
            Rect(t, 8, 4, 8, 2, new Color32(204, 210, 218, 255));
            Rect(t, 7, 11, 10, 3, Color.white);
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeMilkCarton()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 6, 4, 12, 13, new Color32(246, 248, 252, 255));
            Rect(t, 7, 17, 10, 3, new Color32(198, 222, 244, 255)); // gable roof
            Rect(t, 9, 20, 6, 1, new Color32(78, 152, 218, 255));
            Rect(t, 6, 8, 12, 5, new Color32(78, 152, 218, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeOfficePaper()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 5, 4, 12, 15, new Color32(226, 232, 240, 255));
            Rect(t, 7, 6, 12, 15, Color.white);
            Rect(t, 9, 17, 8, 1, new Color32(126, 144, 174, 255));
            Rect(t, 9, 14, 8, 1, new Color32(126, 144, 174, 255));
            Rect(t, 9, 11, 6, 1, new Color32(126, 144, 174, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakePlasticJug()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 6, 4, 12, 14, new Color32(226, 238, 248, 255));
            Rect(t, 9, 18, 6, 3, new Color32(68, 146, 218, 255)); // blue cap
            Rect(t, 14, 9, 3, 6, Clear); // handle cutout
            Rect(t, 17, 8, 2, 8, new Color32(204, 222, 238, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        // --- Special Waste Icons ---
        private static Texture2D MakeAerosolCan()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 7, 4, 10, 14, new Color32(76, 86, 98, 255));
            Rect(t, 8, 18, 8, 2, new Color32(198, 204, 214, 255));
            Rect(t, 10, 20, 4, 2, new Color32(228, 68, 56, 255)); // spray nozzle
            Rect(t, 8, 8, 8, 6, new Color32(246, 198, 52, 255));  // hazard label
            Rect(t, 11, 9, 2, 4, Ink);
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeBleachBottle()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 6, 4, 12, 13, new Color32(242, 238, 214, 255));
            Rect(t, 9, 17, 5, 4, new Color32(226, 68, 58, 255)); // red hazard cap
            Rect(t, 8, 7, 8, 7, new Color32(232, 184, 48, 255));
            Rect(t, 11, 8, 2, 4, new Color32(188, 38, 36, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeBrokenPhone()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 7, 3, 10, 18, new Color32(46, 50, 60, 255));
            Rect(t, 8, 5, 8, 14, new Color32(72, 112, 148, 255));
            // Crack lines across screen
            for (int i = 0; i < 7; i++) t.SetPixel(9 + i, 16 - i, Color.white);
            for (int i = 0; i < 4; i++) t.SetPixel(12 + i, 13 + i, Color.white);
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeMotorOil()
        {
            Texture2D t = NewTex(24, 24);
            Rect(t, 5, 4, 14, 13, new Color32(48, 52, 60, 255));
            Rect(t, 6, 17, 5, 4, new Color32(236, 186, 46, 255)); // oil cap spout
            Rect(t, 8, 7, 8, 6, new Color32(232, 118, 42, 255));
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        private static Texture2D MakeSyringe()
        {
            Texture2D t = NewTex(24, 24);
            for (int i = 0; i < 11; i++)
            {
                Rect(t, 6 + i, 6 + i, 3, 3, new Color32(226, 240, 248, 255));
            }
            Rect(t, 17, 17, 4, 1, new Color32(188, 198, 208, 255)); // needle tip
            Rect(t, 4, 4, 4, 4, new Color32(222, 74, 72, 255));     // plunger
            Outline(t, Ink);
            t.Apply();
            return t;
        }

        // --- Drawing & Import Helpers ---
        private static void Save(string key, Texture2D tex, List<string> paths)
        {
            string p = ExpandedSpriteFolder + "/" + key + ".png";
            File.WriteAllBytes(p, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            paths.Add(p);
        }

        private static void ConfigureIcon(string path)
        {
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.spritePixelsPerUnit = 16f;
            ti.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings st = new TextureImporterSettings();
            ti.ReadTextureSettings(st);
            st.spriteMeshType = SpriteMeshType.FullRect;
            st.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(st);
            ti.SaveAndReimport();
        }

        private static Texture2D NewTex(int w, int h)
        {
            Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color32[] arr = new Color32[w * h];
            for (int i = 0; i < arr.Length; i++) arr[i] = Clear;
            t.SetPixels32(arr);
            return t;
        }

        private static void Rect(Texture2D t, int x0, int y0, int w, int h, Color32 c)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(t.height, y0 + h); y++)
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(t.width, x0 + w); x++)
                    t.SetPixel(x, y, c);
        }

        private static void Circle(Texture2D t, int cx, int cy, int r, Color32 c)
        {
            int r2 = r * r;
            for (int y = Mathf.Max(0, cy - r); y <= Mathf.Min(t.height - 1, cy + r); y++)
                for (int x = Mathf.Max(0, cx - r); x <= Mathf.Min(t.width - 1, cx + r); x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r2)
                        t.SetPixel(x, y, c);
        }

        private static void Outline(Texture2D t, Color32 ink)
        {
            int w = t.width, h = t.height;
            Color32[] src = t.GetPixels32();
            Color32[] dst = (Color32[])src.Clone();
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (src[y * w + x].a != 0) continue;
                    bool near =
                        (x > 0 && src[y * w + x - 1].a != 0) ||
                        (x < w - 1 && src[y * w + x + 1].a != 0) ||
                        (y > 0 && src[(y - 1) * w + x].a != 0) ||
                        (y < h - 1 && src[(y + 1) * w + x].a != 0);
                    if (near) dst[y * w + x] = ink;
                }
            }
            t.SetPixels32(dst);
        }
    }
}
