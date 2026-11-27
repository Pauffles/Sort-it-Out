using System.IO;
using SortItOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Updates TrashBagBin.prefab with the Plastic Black Auto-Lid Trash Bin sprites (6 closed/open states) & audio,
    /// builds Assets/PREFABS/GuardDogObstacle.prefab (and updates LeashedDog.prefab) with
    /// Carried Trash removal + punchy Bark SFX & visual WOOF!/BARK! popup, and binds audio clips across prefabs & UI scenes.
    /// </summary>
    public static class TraditionalBinAndDogPrefabBuilder
    {
        private const string BinSpritesRoot = "Assets/Interaction/Sprites/TrashBin";
        private const string TrashBagBinPrefabPath = "Assets/PREFABS/Interaction/TrashBagBin.prefab";
        private const string LeashedDogPrefabPath = "Assets/PREFABS/Interaction/LeashedDog.prefab";
        private const string GuardDogPrefabPath = "Assets/PREFABS/GuardDogObstacle.prefab";
        private const string SparklePrefabPath = "Assets/PREFABS/Interaction/SparkleTrashPickup.prefab";
        private const string DropOffPrefabPath = "Assets/PREFABS/Interaction/TrashDropOffZone.prefab";
        private const string PropStoragePrefabPath = "Assets/PREFABS/Interaction/InteractablePropStorage.prefab";
        private const string HudPrefabPath = "Assets/PREFABS/Interaction/TrashHUD.prefab";
        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        private const string SortingScenePath = "Assets/Scenes/SortingMinigame.unity";
        private const string PowerupsShopScenePath = "Assets/Scenes/PowerupsShop.unity";

        private const string SfxPickupPath = "Assets/Resources/Audio/sfx_pickup_trash.wav";
        private const string SfxOpenPath = "Assets/Resources/Audio/sfx_furniture_open.wav";
        private const string SfxTakePath = "Assets/Resources/Audio/sfx_furniture_take.wav";
        private const string SfxThrowBinPath = "Assets/Resources/Audio/sfx_throw_bin.wav";
        private const string SfxBinLidOpenPath = "Assets/Resources/Audio/sfx_bin_lid_open.wav";
        private const string SfxBinLidClosePath = "Assets/Resources/Audio/sfx_bin_lid_close.wav";
        private const string SfxDogBarkPath = "Assets/Resources/Audio/sfx_dog_bark.wav";
        private const string SfxDogBitePath = "Assets/Resources/Audio/sfx_dog_bite.wav";
        private const string SfxSortCorrectPath = "Assets/Resources/Audio/sfx_sort_correct.wav";
        private const string SfxSortWrongPath = "Assets/Resources/Audio/sfx_sort_wrong.wav";
        private const string SfxWinPath = "Assets/Resources/Audio/sfx_win_fanfare.wav";
        private const string SfxLosePath = "Assets/Resources/Audio/sfx_lose_jingle.wav";
        private const string SfxShopBuyPath = "Assets/Resources/Audio/sfx_shop_buy.wav";

        public static void RebuildTraditionalTrashBinPrefab()
        {
            string emptyPath = BinSpritesRoot + "/trashbag_empty.png";
            string midPath = BinSpritesRoot + "/trashbag_mid.png";
            string fullPath = BinSpritesRoot + "/trashbag_full.png";
            string emptyOpenPath = BinSpritesRoot + "/trashbag_empty_open.png";
            string midOpenPath = BinSpritesRoot + "/trashbag_mid_open.png";
            string fullOpenPath = BinSpritesRoot + "/trashbag_full_open.png";

            AssetDatabase.Refresh();
            AssetDatabase.StartAssetEditing();
            try
            {
                // 80x80 at PPU 32 = 2.5 x 2.5 world units (sharp matte black plastic bin)
                ProvidedTilesetHouseLibrary.ConfigureSpriteImporter(emptyPath, 32f);
                ProvidedTilesetHouseLibrary.ConfigureSpriteImporter(midPath, 32f);
                ProvidedTilesetHouseLibrary.ConfigureSpriteImporter(fullPath, 32f);
                ProvidedTilesetHouseLibrary.ConfigureSpriteImporter(emptyOpenPath, 32f);
                ProvidedTilesetHouseLibrary.ConfigureSpriteImporter(midOpenPath, 32f);
                ProvidedTilesetHouseLibrary.ConfigureSpriteImporter(fullOpenPath, 32f);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            if (!File.Exists(TrashBagBinPrefabPath)) return;

            Sprite spEmpty = AssetDatabase.LoadAssetAtPath<Sprite>(emptyPath);
            Sprite spMid = AssetDatabase.LoadAssetAtPath<Sprite>(midPath);
            Sprite spFull = AssetDatabase.LoadAssetAtPath<Sprite>(fullPath);
            Sprite spEmptyOpen = AssetDatabase.LoadAssetAtPath<Sprite>(emptyOpenPath);
            Sprite spMidOpen = AssetDatabase.LoadAssetAtPath<Sprite>(midOpenPath);
            Sprite spFullOpen = AssetDatabase.LoadAssetAtPath<Sprite>(fullOpenPath);
            AudioClip throwSfx = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxThrowBinPath);
            AudioClip lidOpenClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxBinLidOpenPath);
            AudioClip lidCloseClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxBinLidClosePath);

            GameObject contents = PrefabUtility.LoadPrefabContents(TrashBagBinPrefabPath);
            try
            {
                TrashBagBin bin = contents.GetComponent<TrashBagBin>();
                if (bin != null)
                {
                    SerializedObject so = new SerializedObject(bin);
                    so.FindProperty("interactRadius").floatValue = 2.6f;
                    so.FindProperty("lidOpenRadius").floatValue = 3.6f;
                    if (spEmpty != null) so.FindProperty("emptySprite").objectReferenceValue = spEmpty;
                    if (spMid != null) so.FindProperty("halfFullSprite").objectReferenceValue = spMid;
                    if (spFull != null) so.FindProperty("fullSprite").objectReferenceValue = spFull;
                    if (spEmptyOpen != null) so.FindProperty("emptyOpenSprite").objectReferenceValue = spEmptyOpen;
                    if (spMidOpen != null) so.FindProperty("halfFullOpenSprite").objectReferenceValue = spMidOpen;
                    if (spFullOpen != null) so.FindProperty("fullOpenSprite").objectReferenceValue = spFullOpen;
                    if (throwSfx != null) so.FindProperty("throwInBinSfx").objectReferenceValue = throwSfx;
                    if (lidOpenClip != null) so.FindProperty("lidOpenSfx").objectReferenceValue = lidOpenClip;
                    if (lidCloseClip != null) so.FindProperty("lidCloseSfx").objectReferenceValue = lidCloseClip;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                Transform visT = contents.transform.Find("BinVisual");
                if (visT != null)
                {
                    SpriteRenderer sr = visT.GetComponent<SpriteRenderer>();
                    if (sr != null && spEmpty != null) sr.sprite = spEmpty;
                }

                BoxCollider2D bc = contents.GetComponent<BoxCollider2D>();
                if (bc != null)
                {
                    bc.size = new Vector2(1.35f, 1.05f);
                    bc.offset = new Vector2(0f, -0.35f);
                }

                PrefabUtility.SaveAsPrefabAsset(contents, TrashBagBinPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }

            Debug.Log("[TraditionalBinAndDogPrefabBuilder] Updated TrashBagBin.prefab with Plastic Black Auto-Lid sprites & SFX.");
        }

        public static void BuildGuardDogObstaclePrefab()
        {
            if (!File.Exists(LeashedDogPrefabPath))
            {
                Debug.LogWarning("[TraditionalBinAndDogPrefabBuilder] Missing base dog prefab at " + LeashedDogPrefabPath);
                return;
            }

            AudioClip barkClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDogBarkPath);
            AudioClip biteClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDogBitePath);
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);

            GameObject contents = PrefabUtility.LoadPrefabContents(LeashedDogPrefabPath);
            try
            {
                Transform radT = contents.transform.Find("RadiusIndicator");
                if (radT != null)
                {
                    SpriteRenderer radSr = radT.GetComponent<SpriteRenderer>();
                    if (radSr != null)
                    {
                        radSr.sortingOrder = 2;
                        radSr.color = new Color(1f, 1f, 1f, 0.72f);
                    }
                }

                // Add crisp floating "WOOF!" / "BARK!" comic popup text above the dog when barking
                Transform dogChild = contents.transform.Find("Dog");
                TextMeshPro barkTmp = null;
                if (dogChild != null)
                {
                    Transform existingPopup = dogChild.Find("BarkPopup");
                    GameObject popupGo = existingPopup != null ? existingPopup.gameObject : new GameObject("BarkPopup");
                    popupGo.transform.SetParent(dogChild, false);
                    popupGo.transform.localPosition = new Vector3(0.45f, 1.45f, 0f);
                    popupGo.transform.localScale = Vector3.one;

                    barkTmp = popupGo.GetComponent<TextMeshPro>();
                    if (barkTmp == null) barkTmp = popupGo.AddComponent<TextMeshPro>();
                    if (font != null) barkTmp.font = font;
                    barkTmp.text = "WOOF!";
                    barkTmp.fontSize = 4.6f;
                    barkTmp.fontStyle = FontStyles.Bold;
                    barkTmp.alignment = TextAlignmentOptions.Center;
                    barkTmp.color = new Color(1f, 0.88f, 0.22f, 1f);
                    barkTmp.outlineColor = new Color32(36, 16, 12, 255);
                    barkTmp.outlineWidth = 0.25f;
                    barkTmp.sortingOrder = 19;
                    RectTransform rt = popupGo.GetComponent<RectTransform>();
                    if (rt != null) rt.sizeDelta = new Vector2(3.6f, 1.2f);
                    popupGo.SetActive(false);
                }

                LeashedDogObstacle dog = contents.GetComponent<LeashedDogObstacle>();
                if (dog != null)
                {
                    SerializedObject so = new SerializedObject(dog);
                    so.FindProperty("leashRadius").floatValue = 3.6f;
                    so.FindProperty("patrolSpeed").floatValue = 1.6f;
                    so.FindProperty("chaseSpeed").floatValue = 3.9f;
                    so.FindProperty("biteRange").floatValue = 1.15f;
                    so.FindProperty("trashPenalty").intValue = 3;
                    so.FindProperty("biteCooldown").floatValue = 2.1f;
                    so.FindProperty("showRadiusIndicator").boolValue = true;
                    so.FindProperty("removeCarriedTrashOnly").boolValue = true;
                    so.FindProperty("removeAllCarriedTrash").boolValue = true;
                    so.FindProperty("barkCooldown").floatValue = 1.5f;
                    if (barkTmp != null) so.FindProperty("barkPopupText").objectReferenceValue = barkTmp;
                    if (barkClip != null) so.FindProperty("barkSfx").objectReferenceValue = barkClip;
                    if (biteClip != null) so.FindProperty("biteSfx").objectReferenceValue = biteClip;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                contents.name = "LeashedDog";
                PrefabUtility.SaveAsPrefabAsset(contents, LeashedDogPrefabPath);

                contents.name = "GuardDogObstacle";
                PrefabUtility.SaveAsPrefabAsset(contents, GuardDogPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }

            Debug.Log("[TraditionalBinAndDogPrefabBuilder] Built " + GuardDogPrefabPath + " with live Bark SFX + WOOF! popup.");
        }

        public static void WirePrefabAndSharedSceneAudio()
        {
            AudioClip pickupClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxPickupPath);
            AudioClip openClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxOpenPath);
            AudioClip takeClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxTakePath);
            AudioClip throwClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxThrowBinPath);
            AudioClip sortOkClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxSortCorrectPath);
            AudioClip sortBadClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxSortWrongPath);
            AudioClip winClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxWinPath);
            AudioClip loseClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxLosePath);
            AudioClip buyClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxShopBuyPath);

            UpdatePrefabField(SparklePrefabPath, typeof(SparkleTrashPickup), "collectSfx", pickupClip);
            UpdatePrefabField(DropOffPrefabPath, typeof(TrashDropOffZone), "depositSfx", throwClip);
            UpdatePrefabField(PropStoragePrefabPath, typeof(StorageChestInteractable), "openSfx", openClip);
            UpdatePrefabField(PropStoragePrefabPath, typeof(StorageChestInteractable), "takeItemSfx", takeClip);
            UpdatePrefabField(HudPrefabPath, typeof(StorageChestUI), "slotClickSfx", null);

            if (File.Exists(SortingScenePath))
            {
                Scene s = EditorSceneManager.OpenScene(SortingScenePath, OpenSceneMode.Single);
                SortingMinigameController ctrl = UnityEngine.Object.FindAnyObjectByType<SortingMinigameController>();
                if (ctrl != null)
                {
                    SerializedObject so = new SerializedObject(ctrl);
                    if (sortOkClip != null) so.FindProperty("correctSortSfx").objectReferenceValue = sortOkClip;
                    if (sortBadClip != null) so.FindProperty("wrongSortSfx").objectReferenceValue = sortBadClip;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                SortingResultsUI res = UnityEngine.Object.FindAnyObjectByType<SortingResultsUI>();
                if (res != null)
                {
                    SerializedObject so = new SerializedObject(res);
                    if (winClip != null) so.FindProperty("winSfx").objectReferenceValue = winClip;
                    if (loseClip != null) so.FindProperty("loseSfx").objectReferenceValue = loseClip;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                EditorSceneManager.MarkSceneDirty(s);
                EditorSceneManager.SaveScene(s, SortingScenePath);
            }

            if (File.Exists(PowerupsShopScenePath))
            {
                Scene s = EditorSceneManager.OpenScene(PowerupsShopScenePath, OpenSceneMode.Single);
                PowerupsShopController shop = UnityEngine.Object.FindAnyObjectByType<PowerupsShopController>();
                if (shop != null && buyClip != null)
                {
                    SerializedObject so = new SerializedObject(shop);
                    so.FindProperty("purchaseSfx").objectReferenceValue = buyClip;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                EditorSceneManager.MarkSceneDirty(s);
                EditorSceneManager.SaveScene(s, PowerupsShopScenePath);
            }
        }

        private static void UpdatePrefabField(string prefabPath, System.Type componentType, string propName, Object value)
        {
            if (!File.Exists(prefabPath)) return;

            GameObject contents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Component comp = contents.GetComponentInChildren(componentType, true);
                if (comp != null)
                {
                    SerializedObject so = new SerializedObject(comp);
                    SerializedProperty prop = so.FindProperty(propName);
                    if (prop != null)
                    {
                        prop.objectReferenceValue = value;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                    }
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }
    }
}
