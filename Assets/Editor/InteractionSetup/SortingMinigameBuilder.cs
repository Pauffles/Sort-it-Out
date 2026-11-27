using System.Collections.Generic;
using System.IO;
using SortItOut.Interaction;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace SortItOut.InteractionEditor
{
    /// <summary>
    /// Builds:
    /// 1. LevelCollectionTimer.prefab (1-minute countdown & automatic SortingMinigame transition)
    /// 2. Top-right Countdown Timer UI added to TrashHUD.prefab
    /// 3. LevelCollectionTimer added to Assets/Scenes/Interaction.unity
    /// 4. Complete Assets/Scenes/SortingMinigame.unity (4 bins, drag & click sorting, 3-Star Win/Lose Results)
    /// 5. Registers Interaction.unity and SortingMinigame.unity in Build Settings.
    /// Never modifies SampleScene.unity.
    /// </summary>
    [InitializeOnLoad]
    public static class SortingMinigameBuilder
    {
        private const string InteractionScenePath = "Assets/Scenes/Interaction.unity";
        private const string SortingScenePath = "Assets/Scenes/SortingMinigame.unity";
        private const string PrefabRoot = "Assets/PREFABS/Interaction";
        private const string HudPrefabPath = PrefabRoot + "/TrashHUD.prefab";
        private const string TimerPrefabPath = PrefabRoot + "/LevelCollectionTimer.prefab";
        private const string TmpFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        private const string WhiteSpritePath = "Assets/Interaction/Sprites/ui_white.png";
        private const string AutoBuildPrefKey = "SortItOut_SortingAndTimerBuilt_v1";

        static SortingMinigameBuilder()
        {
            if (Application.isBatchMode) return;
            if (EditorPrefs.GetBool(AutoBuildPrefKey, false)) return;

            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (EditorPrefs.GetBool(AutoBuildPrefKey, false)) return;

                Scene active = SceneManager.GetActiveScene();
                if (active.isDirty)
                {
                    Debug.Log("[SortingMinigameBuilder] Scripts compiled! Save your open scene, then run 'Tools > Sort It Out > Build Timer, Sorting Minigame & Progression'.");
                    return;
                }

                EditorPrefs.SetBool(AutoBuildPrefKey, true);
                BuildAll();
            };
        }

        [MenuItem("Tools/Sort It Out/Build Timer, Sorting Minigame & Progression")]
        public static void BuildAll()
        {
            Dictionary<string, Sprite> sortSprites = SortingSpriteFactory.GenerateAllSprites();
            Sprite whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            if (whiteSprite == null)
            {
                Dictionary<string, Sprite> baseSprites = InteractionSpriteFactory.GenerateAllSprites();
                baseSprites.TryGetValue("ui_white", out whiteSprite);
            }

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
            Directory.CreateDirectory(PrefabRoot);

            // 1. Create reusable LevelCollectionTimer prefab
            GameObject timerPrefab = BuildLevelCollectionTimerPrefab();

            // 2. Add top-right 1:00 Countdown Timer card onto TrashHUD.prefab
            AddTimerToTrashHUDPrefab(whiteSprite, sortSprites["icon_clock"], font);

            // 3. Add LevelCollectionTimer prefab to Interaction.unity (never touches SampleScene!)
            AddTimerToInteractionScene(timerPrefab);

            // 4. Create the complete SortingMinigame.unity scene
            BuildSortingMinigameScene(sortSprites, whiteSprite, font);

            // 5. Ensure Interaction.unity and SortingMinigame.unity are in Build Settings
            EnsureBuildSettingsScenes(new[] { InteractionScenePath, SortingScenePath });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Re-open Interaction.unity so user can hit Play immediately and test the full loop!
            if (File.Exists(InteractionScenePath))
            {
                EditorSceneManager.OpenScene(InteractionScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[SortingMinigameBuilder] Built LevelCollectionTimer.prefab, updated TrashHUD.prefab & Interaction.unity, created Assets/Scenes/SortingMinigame.unity, and updated Build Settings!");
        }

        /// <summary>
        /// Rebuilds ONLY Assets/Scenes/SortingMinigame.unity (preserving Interaction.unity and TrashHUD.prefab).
        /// Called by master V4 auto-builder to refresh the Level Complete Results UI buttons and text.
        /// </summary>
        public static void RebuildSortingMinigameSceneOnly()
        {
            Dictionary<string, Sprite> sortSprites = SortingSpriteFactory.GenerateAllSprites();
            Sprite whiteSprite = AssetDatabase.LoadAssetAtPath<Sprite>(WhiteSpritePath);
            if (whiteSprite == null)
            {
                Dictionary<string, Sprite> baseSprites = InteractionSpriteFactory.GenerateAllSprites();
                baseSprites.TryGetValue("ui_white", out whiteSprite);
            }
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath);
            BuildSortingMinigameScene(sortSprites, whiteSprite, font);
        }

        [MenuItem("Tools/Sort It Out/Reset Saved Star Progress (PlayerPrefs)")]
        public static void ResetSavedProgressMenu()
        {
            LevelProgressionManager.ResetAllProgress();
            Debug.Log("[LevelProgressionManager] Cleared all saved level unlocks and best star counts in PlayerPrefs.");
        }

        // ---------------- 1. TIMER PREFAB ----------------

        private static GameObject BuildLevelCollectionTimerPrefab()
        {
            GameObject root = new GameObject("LevelCollectionTimer");
            LevelCollectionTimer timer = root.AddComponent<LevelCollectionTimer>();

            SerializedObject so = new SerializedObject(timer);
            so.FindProperty("levelIndex").intValue = 1;
            so.FindProperty("replaySceneNameOverride").stringValue = "";
            so.FindProperty("nextLevelSceneName").stringValue = "SampleScene";
            so.FindProperty("sortingMinigameSceneName").stringValue = "SortingMinigame";
            so.FindProperty("baseStarTimeLimitSeconds").floatValue = 60f;
            so.FindProperty("transitionDelaySeconds").floatValue = 0.85f;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TimerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------- 2. UPDATE TRASH HUD PREFAB WITH 1:00 TIMER ----------------

        private static void AddTimerToTrashHUDPrefab(Sprite whiteSprite, Sprite clockSprite, TMP_FontAsset font)
        {
            if (!File.Exists(HudPrefabPath))
            {
                Debug.LogWarning("[SortingMinigameBuilder] TrashHUD.prefab not found at " + HudPrefabPath);
                return;
            }

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(HudPrefabPath);
            try
            {
                TrashHUDController hud = prefabRoot.GetComponent<TrashHUDController>();
                if (hud == null) return;

                // Remove old TimerCard if rebuilding so it stays idempotent
                Transform existing = prefabRoot.transform.Find("TimerCard");
                if (existing != null) Object.DestroyImmediate(existing.gameObject);

                RectTransform timerCard = CreateUIPanel("TimerCard", prefabRoot.transform, whiteSprite, new Color(0.11f, 0.13f, 0.17f, 0.92f));
                SetAnchored(timerCard, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(270f, 114f));
                AddOutline(timerCard.gameObject, new Color(0.32f, 0.36f, 0.44f, 0.9f), new Vector2(2f, -2f));

                // Keep TimerCard behind StorageChestModal so modal covers it cleanly
                Transform modal = prefabRoot.transform.Find("StorageChestModal");
                if (modal != null)
                {
                    timerCard.SetSiblingIndex(modal.GetSiblingIndex());
                }

                // Clock icon
                RectTransform clockRect = CreateUIPanel("ClockIcon", timerCard, clockSprite, Color.white);
                clockRect.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
                SetAnchored(clockRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -14f), new Vector2(28f, 28f));

                TextMeshProUGUI caption = CreateTMP("TimerCaption", timerCard, font, "TIME REMAINING", 15f, FontStyles.Bold, new Color(0.62f, 0.84f, 0.95f, 1f), TextAlignmentOptions.Left);
                SetAnchored(caption.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(52f, -16f), new Vector2(-68f, 24f));

                TextMeshProUGUI timerTxt = CreateTMP("TimerValueText", timerCard, font, "01:00", 42f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
                SetAnchored(timerTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -42f), new Vector2(-32f, 48f));

                RectTransform barBg = CreateUIPanel("TimerBarBG", timerCard, whiteSprite, new Color(0.22f, 0.25f, 0.30f, 1f));
                SetAnchored(barBg, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(-36f, 12f));

                RectTransform fillRect = CreateUIPanel("TimerFill", barBg, whiteSprite, new Color(0.26f, 0.74f, 0.88f, 1f));
                SetStretch(fillRect, Vector2.zero, Vector2.zero);
                UnityEngine.UI.Image fillImg = fillRect.GetComponent<UnityEngine.UI.Image>();
                fillImg.type = UnityEngine.UI.Image.Type.Filled;
                fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                fillImg.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
                fillImg.fillAmount = 1f;

                SerializedObject so = new SerializedObject(hud);
                so.FindProperty("timerPanel").objectReferenceValue = timerCard.gameObject;
                so.FindProperty("timerText").objectReferenceValue = timerTxt;
                so.FindProperty("timerFillImage").objectReferenceValue = fillImg;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(prefabRoot, HudPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        // ---------------- 3. ADD TIMER TO INTERACTION SCENE ----------------

        private static void AddTimerToInteractionScene(GameObject timerPrefab)
        {
            if (!File.Exists(InteractionScenePath) || timerPrefab == null) return;

            Scene scene = EditorSceneManager.OpenScene(InteractionScenePath, OpenSceneMode.Single);
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                if (go.GetComponent<LevelCollectionTimer>() != null)
                {
                    Object.DestroyImmediate(go);
                }
            }

            PrefabUtility.InstantiatePrefab(timerPrefab);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, InteractionScenePath);
        }

        // ---------------- 4. BUILD SORTING MINIGAME SCENE ----------------

        private static void BuildSortingMinigameScene(Dictionary<string, Sprite> sortSprites, Sprite whiteSprite, TMP_FontAsset font)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.backgroundColor = new Color(0.11f, 0.13f, 0.17f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 0f, -10f);

            // EventSystem (InputSystemUIInputModule matching project setup)
            GameObject eventGo = new GameObject("EventSystem");
            eventGo.AddComponent<EventSystem>();
            eventGo.AddComponent<InputSystemUIInputModule>();

            // Root Canvas
            GameObject canvasGo = new GameObject("SortingMinigameCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            UnityEngine.UI.CanvasScaler scaler = canvasGo.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            SortingMinigameController controller = canvasGo.AddComponent<SortingMinigameController>();
            SortingResultsUI resultsUI = canvasGo.AddComponent<SortingResultsUI>();

            // Fullscreen Backdrop
            RectTransform bg = CreateUIPanel("Backdrop", canvasGo.transform, whiteSprite, new Color(0.12f, 0.15f, 0.20f, 1f));
            SetStretch(bg, Vector2.zero, Vector2.zero);

            // ---- TOP HEADER BAR ----
            RectTransform header = CreateUIPanel("HeaderBar", canvasGo.transform, whiteSprite, new Color(0.08f, 0.10f, 0.14f, 0.96f));
            SetAnchored(header, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 96f));

            TextMeshProUGUI titleTxt = CreateTMP("Title", header, font, "SORT IT OUT! — WASTE SEGREGATION", 28f, FontStyles.Bold, new Color(0.96f, 0.82f, 0.34f, 1f), TextAlignmentOptions.Left);
            SetAnchored(titleTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(36f, -14f), new Vector2(-40f, 36f));

            TextMeshProUGUI summaryTxt = CreateTMP("CollectionSummary", header, font, "ALL TRASH: PASS   |   TIME LIMIT: PASS", 17f, FontStyles.Normal, new Color(0.76f, 0.82f, 0.90f, 1f), TextAlignmentOptions.Left);
            SetAnchored(summaryTxt.rectTransform, new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(36f, 14f), new Vector2(-40f, 26f));

            TextMeshProUGUI sortedTxt = CreateTMP("SortedProgress", header, font, "SORTED:  0 / 0", 30f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchored(sortedTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(80f, 0f), new Vector2(320f, 46f));

            TextMeshProUGUI mistakesTxt = CreateTMP("MistakesText", header, font, "MISTAKES: 0", 24f, FontStyles.Bold, new Color(0.45f, 0.92f, 0.54f, 1f), TextAlignmentOptions.Right);
            SetAnchored(mistakesTxt.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-36f, 0f), new Vector2(380f, 44f));

            // ---- FEEDBACK BANNER ----
            RectTransform fbBanner = CreateUIPanel("FeedbackBanner", canvasGo.transform, whiteSprite, new Color(0.14f, 0.46f, 0.25f, 0.95f));
            SetAnchored(fbBanner, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(780f, 50f));
            AddOutline(fbBanner.gameObject, new Color(1f, 1f, 1f, 0.25f), new Vector2(2f, -2f));
            TextMeshProUGUI fbTxt = CreateTMP("FeedbackText", fbBanner, font, "Correct!", 22f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(fbTxt.rectTransform, new Vector2(16f, 4f), new Vector2(-16f, -4f));
            fbBanner.gameObject.SetActive(false);

            // ---- 4 SORTING BINS ROW (placed before DraggableTrashCard in hierarchy so dragged card renders on top!) ----
            RectTransform binsContainer = CreateEmptyRect("SortingBinsRow", canvasGo.transform);
            SetAnchored(binsContainer, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 54f), new Vector2(1660f, 380f));
            UnityEngine.UI.HorizontalLayoutGroup binLayout = binsContainer.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            binLayout.spacing = 28f;
            binLayout.childAlignment = TextAnchor.MiddleCenter;
            binLayout.childControlWidth = true;
            binLayout.childControlHeight = true;
            binLayout.childForceExpandWidth = true;
            binLayout.childForceExpandHeight = true;

            List<SortingBinUI> bins = new List<SortingBinUI>
            {
                CreateSortingBin("Bin_Nabubulok_Green", binsContainer, TrashCategory.Nabubulok, sortSprites["bin_green"], whiteSprite, font, new Color(0.14f, 0.36f, 0.20f, 0.96f)),
                CreateSortingBin("Bin_DiNabubulok_Blue", binsContainer, TrashCategory.DiNabubulok, sortSprites["bin_blue"], whiteSprite, font, new Color(0.13f, 0.28f, 0.48f, 0.96f)),
                CreateSortingBin("Bin_Recyclable_Red", binsContainer, TrashCategory.Recyclable, sortSprites["bin_red"], whiteSprite, font, new Color(0.46f, 0.15f, 0.16f, 0.96f)),
                CreateSortingBin("Bin_SpecialWaste_Black", binsContainer, TrashCategory.SpecialWaste, sortSprites["bin_black"], whiteSprite, font, new Color(0.15f, 0.17f, 0.21f, 0.96f))
            };

            // ---- UPCOMING QUEUE TRAY (right of active item card) ----
            RectTransform queueCard = CreateUIPanel("UpcomingQueuePanel", canvasGo.transform, whiteSprite, new Color(0.16f, 0.19f, 0.25f, 0.92f));
            SetAnchored(queueCard, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(215f, -225f), new Vector2(450f, 146f));
            AddOutline(queueCard.gameObject, new Color(0.32f, 0.36f, 0.45f, 0.9f), new Vector2(2f, -2f));

            TextMeshProUGUI queueLabel = CreateTMP("QueueCount", queueCard, font, "UP NEXT (0)", 16f, FontStyles.Bold, new Color(0.76f, 0.82f, 0.92f, 1f), TextAlignmentOptions.Left);
            SetAnchored(queueLabel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(-32f, 24f));

            RectTransform queueRow = CreateEmptyRect("QueueIconsRow", queueCard);
            SetAnchored(queueRow, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(418f, 84f));
            UnityEngine.UI.HorizontalLayoutGroup queueHlg = queueRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            queueHlg.spacing = 8f;
            queueHlg.childControlWidth = true;
            queueHlg.childControlHeight = true;
            queueHlg.childForceExpandWidth = true;
            queueHlg.childForceExpandHeight = true;

            List<UnityEngine.UI.Image> queueImgs = new List<UnityEngine.UI.Image>();
            for (int i = 0; i < 6; i++)
            {
                RectTransform slotBg = CreateUIPanel($"QueueSlot_{i}", queueRow, whiteSprite, new Color(0.11f, 0.13f, 0.17f, 0.85f));
                RectTransform iconR = CreateUIPanel("Icon", slotBg, null, Color.white);
                SetStretch(iconR, new Vector2(8f, 8f), new Vector2(-8f, -8f));
                UnityEngine.UI.Image img = iconR.GetComponent<UnityEngine.UI.Image>();
                img.enabled = false;
                img.preserveAspect = true;
                queueImgs.Add(img);
            }

            // ---- ACTIVE DRAGGABLE TRASH ITEM CARD ----
            RectTransform cardRect = CreateUIPanel("ActiveTrashCard", canvasGo.transform, whiteSprite, new Color(0.95f, 0.94f, 0.90f, 1f));
            SetAnchored(cardRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(0f, -335f), new Vector2(360f, 290f));
            cardRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            AddOutline(cardRect.gameObject, new Color(0.95f, 0.78f, 0.28f, 1f), new Vector2(4f, -4f));

            cardRect.gameObject.AddComponent<CanvasGroup>();
            DraggableTrashCard dragCard = cardRect.gameObject.AddComponent<DraggableTrashCard>();

            TextMeshProUGUI dragHint = CreateTMP("DragHint", cardRect, font, "DRAG TO A BIN OR CLICK A BIN BELOW", 14f, FontStyles.Bold, new Color(0.42f, 0.44f, 0.50f, 1f), TextAlignmentOptions.Center);
            SetAnchored(dragHint.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(-20f, 22f));

            RectTransform cardIconBg = CreateUIPanel("IconPlate", cardRect, whiteSprite, new Color(0.16f, 0.18f, 0.22f, 0.10f));
            SetAnchored(cardIconBg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(146f, 146f));

            RectTransform cardIconRect = CreateUIPanel("ItemIcon", cardIconBg, null, Color.white);
            SetStretch(cardIconRect, new Vector2(12f, 12f), new Vector2(-12f, -12f));
            UnityEngine.UI.Image cardIconImg = cardIconRect.GetComponent<UnityEngine.UI.Image>();
            cardIconImg.preserveAspect = true;

            TextMeshProUGUI cardNameTxt = CreateTMP("ItemName", cardRect, font, "Plastic Bottles", 28f, FontStyles.Bold, new Color(0.12f, 0.14f, 0.18f, 1f), TextAlignmentOptions.Center);
            SetAnchored(cardNameTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(-24f, 36f));

            TextMeshProUGUI cardDescTxt = CreateTMP("ItemDesc", cardRect, font, "Cleanable PET plastic bottles.", 16f, FontStyles.Normal, new Color(0.32f, 0.35f, 0.40f, 1f), TextAlignmentOptions.Center);
            SetAnchored(cardDescTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(-24f, 28f));

            SerializedObject dragSo = new SerializedObject(dragCard);
            dragSo.FindProperty("iconImage").objectReferenceValue = cardIconImg;
            dragSo.FindProperty("itemNameText").objectReferenceValue = cardNameTxt;
            dragSo.FindProperty("itemDescriptionText").objectReferenceValue = cardDescTxt;
            dragSo.FindProperty("parentCanvas").objectReferenceValue = canvas;
            dragSo.ApplyModifiedPropertiesWithoutUndo();

            // ---- 3-STAR WIN/LOSE RESULTS SCREEN MODAL ----
            BuildResultsModalUI(canvasGo.transform, resultsUI, sortSprites, whiteSprite, font);

            // Wire SortingMinigameController
            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("activeTrashCard").objectReferenceValue = dragCard;
            ctrlSo.FindProperty("queueCountText").objectReferenceValue = queueLabel;
            ctrlSo.FindProperty("sortedProgressText").objectReferenceValue = sortedTxt;
            ctrlSo.FindProperty("mistakesText").objectReferenceValue = mistakesTxt;
            ctrlSo.FindProperty("collectionSummaryText").objectReferenceValue = summaryTxt;
            ctrlSo.FindProperty("feedbackBanner").objectReferenceValue = fbBanner.gameObject;
            ctrlSo.FindProperty("feedbackBannerBg").objectReferenceValue = fbBanner.GetComponent<UnityEngine.UI.Image>();
            ctrlSo.FindProperty("feedbackBannerText").objectReferenceValue = fbTxt;
            ctrlSo.FindProperty("resultsUI").objectReferenceValue = resultsUI;

            SerializedProperty binsProp = ctrlSo.FindProperty("sortingBins");
            binsProp.arraySize = bins.Count;
            for (int i = 0; i < bins.Count; i++) binsProp.GetArrayElementAtIndex(i).objectReferenceValue = bins[i];

            SerializedProperty queueProp = ctrlSo.FindProperty("upcomingQueueIcons");
            queueProp.arraySize = queueImgs.Count;
            for (int i = 0; i < queueImgs.Count; i++) queueProp.GetArrayElementAtIndex(i).objectReferenceValue = queueImgs[i];

            // Populate standalone demo fallback items (used ONLY if SortingMinigame is played directly without collection)
            string[] demoPaths =
            {
                "Assets/ScriptableObjects/Trash/Recyclable/PlasticBottles.asset",
                "Assets/ScriptableObjects/Trash/Nabubulok/BananaPeel.asset",
                "Assets/ScriptableObjects/Trash/DiNabubulok/StyrofoamCup.asset",
                "Assets/ScriptableObjects/Trash/SpecialWaste/UsedAABattery.asset"
            };
            List<TrashItemData> demos = new List<TrashItemData>();
            foreach (string p in demoPaths)
            {
                TrashItemData item = AssetDatabase.LoadAssetAtPath<TrashItemData>(p);
                if (item != null) demos.Add(item);
            }
            SerializedProperty demoProp = ctrlSo.FindProperty("standaloneDemoItems");
            demoProp.arraySize = demos.Count;
            for (int i = 0; i < demos.Count; i++) demoProp.GetArrayElementAtIndex(i).objectReferenceValue = demos[i];

            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SortingScenePath);
        }

        private static SortingBinUI CreateSortingBin(
            string name,
            Transform parent,
            TrashCategory category,
            Sprite binSprite,
            Sprite whiteSprite,
            TMP_FontAsset font,
            Color panelColor)
        {
            RectTransform root = CreateUIPanel(name, parent, whiteSprite, panelColor);
            UnityEngine.UI.Image bgImg = root.GetComponent<UnityEngine.UI.Image>();
            bgImg.raycastTarget = true;
            AddOutline(root.gameObject, new Color(1f, 1f, 1f, 0.25f), new Vector2(2f, -2f));

            UnityEngine.UI.Button btn = root.gameObject.AddComponent<UnityEngine.UI.Button>();
            btn.targetGraphic = bgImg;

            SortingBinUI binComp = root.gameObject.AddComponent<SortingBinUI>();

            // Highlight border when hovered / dragged over
            RectTransform hiRect = CreateUIPanel("HoverBorder", root, whiteSprite, new Color(1f, 0.95f, 0.55f, 0.22f));
            SetStretch(hiRect, Vector2.zero, Vector2.zero);
            UnityEngine.UI.Image hiImg = hiRect.GetComponent<UnityEngine.UI.Image>();
            hiImg.enabled = false;

            // Top category banner
            RectTransform topBar = CreateUIPanel("TopBar", root, whiteSprite, TrashCategoryUtility.GetBinColor(category));
            SetAnchored(topBar, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 64f));

            TextMeshProUGUI titleTxt = CreateTMP("Title", topBar, font, TrashCategoryUtility.GetDisplayName(category).ToUpper(), 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetAnchored(titleTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-16f, 30f));

            TextMeshProUGUI subTxt = CreateTMP("Subtitle", topBar, font, TrashCategoryUtility.GetBinName(category), 17f, FontStyles.Normal, new Color(1f, 1f, 1f, 0.90f), TextAlignmentOptions.Center);
            SetAnchored(subTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(-16f, 22f));

            // Pixel-art Trash Bin sprite
            RectTransform binImgRect = CreateUIPanel("BinGraphic", root, binSprite, Color.white);
            SetAnchored(binImgRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(164f, 196f));
            UnityEngine.UI.Image binImg = binImgRect.GetComponent<UnityEngine.UI.Image>();
            binImg.preserveAspect = true;

            TextMeshProUGUI countTxt = CreateTMP("SortedCount", root, font, "Sorted: 0", 20f, FontStyles.Bold, new Color(0.95f, 0.96f, 1f, 0.92f), TextAlignmentOptions.Center);
            SetAnchored(countTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(-24f, 28f));

            SerializedObject so = new SerializedObject(binComp);
            so.FindProperty("binCategory").intValue = (int)category;
            so.FindProperty("binButton").objectReferenceValue = btn;
            so.FindProperty("panelBackground").objectReferenceValue = bgImg;
            so.FindProperty("binSpriteImage").objectReferenceValue = binImg;
            so.FindProperty("highlightBorder").objectReferenceValue = hiImg;
            so.FindProperty("titleText").objectReferenceValue = titleTxt;
            so.FindProperty("subtitleText").objectReferenceValue = subTxt;
            so.FindProperty("sortedCountText").objectReferenceValue = countTxt;
            so.ApplyModifiedPropertiesWithoutUndo();

            return binComp;
        }

        private static void BuildResultsModalUI(
            Transform canvasTransform,
            SortingResultsUI resultsUI,
            Dictionary<string, Sprite> sortSprites,
            Sprite whiteSprite,
            TMP_FontAsset font)
        {
            RectTransform modalBackdrop = CreateUIPanel("ResultsModal", canvasTransform, whiteSprite, new Color(0f, 0f, 0f, 0.72f));
            SetStretch(modalBackdrop, Vector2.zero, Vector2.zero);
            modalBackdrop.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            RectTransform card = CreateUIPanel("ResultsCard", modalBackdrop, whiteSprite, new Color(0.12f, 0.15f, 0.20f, 0.98f));
            SetAnchored(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 660f));
            card.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            AddOutline(card.gameObject, new Color(0.95f, 0.78f, 0.28f, 0.9f), new Vector2(3f, -3f));

            TextMeshProUGUI titleTxt = CreateTMP("OutcomeTitle", card, font, "LEVEL COMPLETE!", 48f, FontStyles.Bold, new Color(0.28f, 0.84f, 0.42f, 1f), TextAlignmentOptions.Center);
            SetAnchored(titleTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(-48f, 58f));

            TextMeshProUGUI subTxt = CreateTMP("OutcomeSubtitle", card, font, "Level 1 Cleared  •  Earned 3 / 3 Stars", 22f, FontStyles.Normal, new Color(0.84f, 0.88f, 0.94f, 1f), TextAlignmentOptions.Center);
            SetAnchored(subTxt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(-48f, 32f));

            // 3 Large Stars Row
            RectTransform starsRow = CreateEmptyRect("StarsRow", card);
            SetAnchored(starsRow, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(390f, 114f));
            UnityEngine.UI.HorizontalLayoutGroup starsHlg = starsRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            starsHlg.spacing = 24f;
            starsHlg.childAlignment = TextAnchor.MiddleCenter;
            starsHlg.childControlWidth = true;
            starsHlg.childControlHeight = true;
            starsHlg.childForceExpandWidth = true;
            starsHlg.childForceExpandHeight = true;

            UnityEngine.UI.Image[] starImgs = new UnityEngine.UI.Image[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform sRect = CreateUIPanel($"Star_{i + 1}", starsRow, sortSprites["star_empty"], Color.white);
                UnityEngine.UI.Image sImg = sRect.GetComponent<UnityEngine.UI.Image>();
                sImg.preserveAspect = true;
                starImgs[i] = sImg;
            }

            // Star Conditions Breakdown Card
            RectTransform condBox = CreateUIPanel("ConditionsPanel", card, whiteSprite, new Color(0.08f, 0.10f, 0.14f, 0.92f));
            SetAnchored(condBox, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -274f), new Vector2(800f, 178f));
            AddOutline(condBox.gameObject, new Color(0.28f, 0.32f, 0.40f, 0.9f), new Vector2(1.5f, -1.5f));

            TextMeshProUGUI s1Txt = CreateTMP("Star1Text", condBox, font, "[PASS]  Star 1 — Collect All Level Trash", 21f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            s1Txt.enableAutoSizing = true;
            s1Txt.fontSizeMin = 15f;
            s1Txt.fontSizeMax = 21f;
            SetAnchored(s1Txt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(-48f, 38f));

            TextMeshProUGUI s2Txt = CreateTMP("Star2Text", condBox, font, "[PASS]  Star 2 — Finish Within Time Limit", 21f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            s2Txt.enableAutoSizing = true;
            s2Txt.fontSizeMin = 15f;
            s2Txt.fontSizeMax = 21f;
            SetAnchored(s2Txt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, -70f), new Vector2(-48f, 38f));

            TextMeshProUGUI s3Txt = CreateTMP("Star3Text", condBox, font, "[PASS]  Star 3 — SORTED OUT!", 21f, FontStyles.Bold, Color.white, TextAlignmentOptions.Left);
            s3Txt.enableAutoSizing = true;
            s3Txt.fontSizeMin = 15f;
            s3Txt.fontSizeMax = 21f;
            SetAnchored(s3Txt.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(24f, -120f), new Vector2(-48f, 38f));

            // Progression Status Text
            TextMeshProUGUI progTxt = CreateTMP("ProgressionStatus", card, font, "Saved Best: 0 / 3 Stars", 20f, FontStyles.Bold, new Color(0.96f, 0.84f, 0.36f, 1f), TextAlignmentOptions.Center);
            SetAnchored(progTxt.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 130f), new Vector2(-48f, 36f));

            // ---- WIN BUTTONS ROW (1 to 3 Stars): [Upgradables Shop] [Map] [Next Level] ----
            RectTransform winBtnRow = CreateEmptyRect("WinButtonsRow", card);
            SetAnchored(winBtnRow, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(800f, 72f));
            UnityEngine.UI.HorizontalLayoutGroup winHlg = winBtnRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            winHlg.spacing = 20f;
            winHlg.childControlWidth = true;
            winHlg.childControlHeight = true;
            winHlg.childForceExpandWidth = true;
            winHlg.childForceExpandHeight = true;

            // 1. Upgradables Shop Button (left)
            RectTransform shopRect = CreateUIPanel("UpgradablesShopButton", winBtnRow, whiteSprite, new Color(0.84f, 0.56f, 0.14f, 1f));
            shopRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            AddOutline(shopRect.gameObject, new Color(1f, 1f, 1f, 0.3f), new Vector2(2f, -2f));
            UnityEngine.UI.Button shopBtn = shopRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            shopBtn.targetGraphic = shopRect.GetComponent<UnityEngine.UI.Image>();
            TextMeshProUGUI shopTxt = CreateTMP("UpgradablesShopLabel", shopRect, font, "Upgradables Shop", 23f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            shopTxt.enableAutoSizing = true;
            shopTxt.fontSizeMin = 17f;
            shopTxt.fontSizeMax = 24f;
            SetStretch(shopTxt.rectTransform, new Vector2(10f, 0f), new Vector2(-10f, 0f));

            // 2. Map Button (center — ALWAYS returns to Neighborhood Map)
            RectTransform mapRect = CreateUIPanel("MapButton", winBtnRow, whiteSprite, new Color(0.20f, 0.48f, 0.78f, 1f));
            mapRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            AddOutline(mapRect.gameObject, new Color(1f, 1f, 1f, 0.3f), new Vector2(2f, -2f));
            UnityEngine.UI.Button mapBtn = mapRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            mapBtn.targetGraphic = mapRect.GetComponent<UnityEngine.UI.Image>();
            TextMeshProUGUI mapTxt = CreateTMP("MapLabel", mapRect, font, "Map", 25f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(mapTxt.rectTransform, new Vector2(10f, 0f), new Vector2(-10f, 0f));

            // 3. Dedicated Next Level Button (right, next to Map)
            RectTransform nextRect = CreateUIPanel("NextLevelButton", winBtnRow, whiteSprite, new Color(0.18f, 0.64f, 0.34f, 1f));
            nextRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            AddOutline(nextRect.gameObject, new Color(1f, 1f, 1f, 0.3f), new Vector2(2f, -2f));
            UnityEngine.UI.Button nextBtn = nextRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            nextBtn.targetGraphic = nextRect.GetComponent<UnityEngine.UI.Image>();
            TextMeshProUGUI nextTxt = CreateTMP("NextLevelLabel", nextRect, font, "Next Level", 25f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(nextTxt.rectTransform, new Vector2(10f, 0f), new Vector2(-10f, 0f));

            // ---- LOSE BUTTONS ROW (0 Stars): ONLY [Replay Level] and [Back to Main Menu] ----
            RectTransform loseBtnRow = CreateEmptyRect("LoseButtonsRow", card);
            SetAnchored(loseBtnRow, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(680f, 72f));
            UnityEngine.UI.HorizontalLayoutGroup loseHlg = loseBtnRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            loseHlg.spacing = 24f;
            loseHlg.childControlWidth = true;
            loseHlg.childControlHeight = true;
            loseHlg.childForceExpandWidth = true;
            loseHlg.childForceExpandHeight = true;

            // 1. Replay Level Button (shown ONLY on 0-Star failure)
            RectTransform replayRect = CreateUIPanel("ReplayButton", loseBtnRow, whiteSprite, new Color(0.22f, 0.44f, 0.78f, 1f));
            replayRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            AddOutline(replayRect.gameObject, new Color(1f, 1f, 1f, 0.3f), new Vector2(2f, -2f));
            UnityEngine.UI.Button replayBtn = replayRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            replayBtn.targetGraphic = replayRect.GetComponent<UnityEngine.UI.Image>();
            TextMeshProUGUI replayTxt = CreateTMP("ReplayLabel", replayRect, font, "Replay Level", 25f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            SetStretch(replayTxt.rectTransform, new Vector2(10f, 0f), new Vector2(-10f, 0f));

            // 2. Back to Main Menu Button (shown ONLY on 0-Star failure)
            RectTransform menuRect = CreateUIPanel("BackToMainMenuButton", loseBtnRow, whiteSprite, new Color(0.46f, 0.24f, 0.28f, 1f));
            menuRect.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            AddOutline(menuRect.gameObject, new Color(1f, 1f, 1f, 0.3f), new Vector2(2f, -2f));
            UnityEngine.UI.Button menuBtn = menuRect.gameObject.AddComponent<UnityEngine.UI.Button>();
            menuBtn.targetGraphic = menuRect.GetComponent<UnityEngine.UI.Image>();
            TextMeshProUGUI menuTxt = CreateTMP("BackToMainMenuLabel", menuRect, font, "Back to Main Menu", 24f, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            menuTxt.enableAutoSizing = true;
            menuTxt.fontSizeMin = 18f;
            menuTxt.fontSizeMax = 25f;
            SetStretch(menuTxt.rectTransform, new Vector2(10f, 0f), new Vector2(-10f, 0f));

            loseBtnRow.gameObject.SetActive(false);
            modalBackdrop.gameObject.SetActive(false);

            // Wire SortingResultsUI
            SerializedObject resSo = new SerializedObject(resultsUI);
            resSo.FindProperty("modalRoot").objectReferenceValue = modalBackdrop.gameObject;
            resSo.FindProperty("outcomeTitleText").objectReferenceValue = titleTxt;
            resSo.FindProperty("outcomeSubtitleText").objectReferenceValue = subTxt;
            resSo.FindProperty("starFilledSprite").objectReferenceValue = sortSprites["star_filled"];
            resSo.FindProperty("starEmptySprite").objectReferenceValue = sortSprites["star_empty"];
            resSo.FindProperty("star1StatusText").objectReferenceValue = s1Txt;
            resSo.FindProperty("star2StatusText").objectReferenceValue = s2Txt;
            resSo.FindProperty("star3StatusText").objectReferenceValue = s3Txt;
            resSo.FindProperty("progressionStatusText").objectReferenceValue = progTxt;
            resSo.FindProperty("winButtonsRow").objectReferenceValue = winBtnRow.gameObject;
            resSo.FindProperty("shopButton").objectReferenceValue = shopBtn;
            resSo.FindProperty("mapButton").objectReferenceValue = mapBtn;
            resSo.FindProperty("nextLevelButton").objectReferenceValue = nextBtn;
            resSo.FindProperty("nextLevelButtonText").objectReferenceValue = nextTxt;
            resSo.FindProperty("loseButtonsRow").objectReferenceValue = loseBtnRow.gameObject;
            resSo.FindProperty("replayButton").objectReferenceValue = replayBtn;
            resSo.FindProperty("mainMenuButton").objectReferenceValue = menuBtn;
            resSo.FindProperty("lockedBadgeObject").objectReferenceValue = null;

            SerializedProperty starsProp = resSo.FindProperty("starImages");
            starsProp.arraySize = 3;
            for (int i = 0; i < 3; i++) starsProp.GetArrayElementAtIndex(i).objectReferenceValue = starImgs[i];
            resSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------- 5. BUILD SETTINGS REGISTRATION ----------------

        private static void EnsureBuildSettingsScenes(string[] scenePathsToEnsure)
        {
            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool modified = false;

            foreach (string path in scenePathsToEnsure)
            {
                if (!File.Exists(path)) continue;

                int existingIdx = list.FindIndex(s => s.path == path);
                if (existingIdx < 0)
                {
                    list.Add(new EditorBuildSettingsScene(path, true));
                    modified = true;
                }
                else if (!list[existingIdx].enabled)
                {
                    list[existingIdx].enabled = true;
                    modified = true;
                }
            }

            if (modified)
            {
                EditorBuildSettings.scenes = list.ToArray();
            }
        }

        // ---------------- UI HELPER UTILITIES ----------------

        private static RectTransform CreateEmptyRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static RectTransform CreateUIPanel(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return go.GetComponent<RectTransform>();
        }

        private static TextMeshProUGUI CreateTMP(string name, Transform parent, TMP_FontAsset font, string text, float size, FontStyles style, Color color, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void AddOutline(GameObject go, Color color, Vector2 distance)
        {
            UnityEngine.UI.Outline outline = go.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
        }

        private static void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
        }

        private static void SetStretch(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }
    }
}
